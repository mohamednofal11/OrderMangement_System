using Microsoft.EntityFrameworkCore;
using Order_Management_System.Assist.interfaces_service;
using Order_Management_System.Domain;
using Order_Management_System.DTO;
using Order_Management_System.Entity;
using Order_Management_System.Exceptions;
using Order_Management_System.Notifications;
using Order_Management_System.Payments;
using Order_Management_System.Repo.Repo_Interfaces;
using Order_Management_System.Services.Service_Interfaces;

namespace Order_Management_System.Services.Service_classes
{
    public class OrderService : IOrderService
    {
        private const decimal MaxOrderTotal = 9_999_999_999_999m;

        private readonly Iorderrepo _orderRepo;
        private readonly IproductRepo _productRepo;
        private readonly ICustomerRepository _customerRepo;
        private readonly IPaymentService _paymentService;
        private readonly IEmailService _emailService;
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            Iorderrepo orderRepo,
            IproductRepo productRepo,
            ICustomerRepository customerRepo,
            IPaymentService paymentService,
            IEmailService emailService,
            ILogger<OrderService> logger)
        {
            _orderRepo = orderRepo;
            _productRepo = productRepo;
            _customerRepo = customerRepo;
            _paymentService = paymentService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<OrderDetailsDto> Create_Order(string userId, orderDto request)
        {
            ArgumentNullException.ThrowIfNull(request);

            // 1. who is ordering - always derived from the identity, never from the request
            var customer = await _customerRepo.GetByUserIdAsync(userId)
                ?? throw new ForbiddenException("No customer profile is linked to this account.");
            if (!customer.IsActive)
                throw new ForbiddenException("This customer account is inactive.");

            // 2. validate the request shape
            if (request.PaymentMethod is null || !Enum.IsDefined(request.PaymentMethod.Value))
                throw new BadRequestException("A valid payment method is required (CashOnDelivery, CreditCard or Wallet).");
            if (request.Items == null || request.Items.Count == 0)
                throw new BadRequestException("An order must contain at least one item.");

            var requested = new Dictionary<int, long>();
            var productOrder = new List<int>();
            foreach (var line in request.Items)
            {
                if (line == null || line.ProductId <= 0)
                    throw new BadRequestException("Every item needs a valid product id.");
                if (line.Quantity <= 0)
                    throw new BadRequestException("Every item quantity must be greater than zero.");

                // duplicate product ids are aggregated before the stock check
                if (requested.TryGetValue(line.ProductId, out var current))
                {
                    requested[line.ProductId] = current + line.Quantity;
                }
                else
                {
                    requested[line.ProductId] = line.Quantity;
                    productOrder.Add(line.ProductId);
                }
            }

            // 3. load the products (tracked) and validate existence + stock for ALL lines before changing anything
            var products = await _productRepo.Get_Products_ForUpdate(productOrder);
            foreach (var productId in productOrder)
            {
                if (!products.TryGetValue(productId, out var found))
                    throw new NotFoundException($"Product {productId} was not found.");

                if (requested[productId] > found.Stock)
                    throw new ConflictException(
                        $"Insufficient stock for product '{found.product_name}' (requested {requested[productId]}, available {found.Stock}).");
            }

            // 4. prices are always taken from the database
            var lineSubtotals = productOrder
                .Select(id => products[id].product_price * requested[id])
                .ToList();
            var subtotal = lineSubtotals.Sum();
            if (subtotal > MaxOrderTotal)
                throw new BadRequestException("The order total is too large.");

            var discount = PricingCalculator.CalculateDiscount(subtotal);
            var total = subtotal - discount;
            var lineDiscounts = PricingCalculator.AllocateDiscount(lineSubtotals, discount);

            // 5. payment (simulated); a failure stops everything before anything is saved
            _paymentService.Process(request.PaymentMethod.Value, total);

            // 6. build the order, items and invoice; deduct stock on the tracked products
            var now = DateTime.UtcNow;
            var order = new Order
            {
                customer = customer,
                order_date = now,
                status = Status.pending,
                PaymentMethod = request.PaymentMethod.Value,
                Total_Amount = total
            };

            for (var i = 0; i < productOrder.Count; i++)
            {
                var stored = products[productOrder[i]];
                var quantity = (int)requested[stored.product_id];

                order.items.Add(new OrderItem
                {
                    product = stored,
                    Quantity = quantity,
                    UnitPrice = stored.product_price,
                    Discount = lineDiscounts[i]
                });

                stored.Stock -= quantity;
            }

            order.invoice.Add(new Invoice { InvoiceDate = now, TotalAmount = total });

            // 7. one SaveChanges persists order, items, invoice and stock atomically
            try
            {
                await _orderRepo.Create_Order(order);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("The stock changed while the order was being placed. Please try again.");
            }

            return ToDetails(order);
        }

        public Task<List<ordersummaryDto>> Get_All_Orders()
        {
            return _orderRepo.Get_All_Orders();
        }

        public async Task<OrderDetailsDto> Get_Order_Byid(int id, string userId, bool isAdmin)
        {
            if (id <= 0)
                throw new BadRequestException("Invalid order id.");

            var order = await _orderRepo.Get_Order_WithDetails(id)
                ?? throw new NotFoundException($"Order {id} was not found.");

            if (!isAdmin)
            {
                var customer = await _customerRepo.GetByUserIdAsync(userId);
                if (customer == null || customer.Customer_id != order.Customer_id)
                    throw new ForbiddenException("You are not allowed to access this order.");
            }

            return ToDetails(order);
        }

        public async Task<ordersummaryDto> Update_Order_Status(int id, Status status, CancellationToken cancellationToken = default)
        {
            if (id <= 0)
                throw new BadRequestException("Invalid order id.");
            if (!Enum.IsDefined(status))
                throw new BadRequestException("Invalid order status.");

            var order = await _orderRepo.Get_Order_ForUpdate(id)
                ?? throw new NotFoundException($"Order {id} was not found.");

            // same status = no change: nothing is saved and no e-mail is sent
            if (order.status == status)
                return ToSummary(order);

            if (!OrderStatusRules.CanTransition(order.status, status))
                throw new ConflictException($"An order that is '{order.status}' cannot change to '{status}'.");

            order.status = status;
            await _orderRepo.SaveChangesAsync();

            await NotifyCustomerAsync(order, cancellationToken);
            return ToSummary(order);
        }

        private async Task NotifyCustomerAsync(Order order, CancellationToken cancellationToken)
        {
            var email = order.customer?.User?.Email;
            if (string.IsNullOrWhiteSpace(email))
                return;

            try
            {
                await _emailService.SendAsync(
                    email,
                    $"Your order #{order.order_id} is now {order.status}",
                    $"Hello {order.customer!.Name},\n\nthe status of your order #{order.order_id} changed to {order.status}.",
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // the status change is already saved; a mail problem must not undo it
                _logger.LogWarning(ex, "Could not send the status e-mail for order {OrderId}", order.order_id);
            }
        }

        private static ordersummaryDto ToSummary(Order order) => new()
        {
            OrderId = order.order_id,
            CustomerName = order.customer?.Name ?? string.Empty,
            TotalAmount = order.Total_Amount,
            Status = order.status.ToString(),
            CreatedAt = order.order_date
        };

        private static OrderDetailsDto ToDetails(Order order)
        {
            var items = order.items
                .OrderBy(i => i.OrderItemId)
                .Select(i => new OrderItemDetailsDto
                {
                    ProductId = i.product_id,
                    ProductName = i.product?.product_name ?? string.Empty,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineSubtotal = i.UnitPrice * i.Quantity,
                    Discount = i.Discount,
                    LineTotal = i.UnitPrice * i.Quantity - i.Discount
                })
                .ToList();

            return new OrderDetailsDto
            {
                OrderId = order.order_id,
                CustomerId = order.Customer_id,
                CustomerName = order.customer?.Name ?? string.Empty,
                Status = order.status.ToString(),
                PaymentMethod = order.PaymentMethod.ToString(),
                OrderDate = order.order_date,
                Subtotal = items.Sum(i => i.LineSubtotal),
                DiscountTotal = items.Sum(i => i.Discount),
                TotalAmount = order.Total_Amount,
                InvoiceId = order.invoice.FirstOrDefault()?.Invoic_id,
                Items = items
            };
        }
    }
}
