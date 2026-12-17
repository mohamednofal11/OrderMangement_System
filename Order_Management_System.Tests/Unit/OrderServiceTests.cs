using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Order_Management_System.DTO;
using Order_Management_System.Entity;
using Order_Management_System.Exceptions;
using Order_Management_System.Payments;
using Order_Management_System.Repo.Repo_classes;
using Order_Management_System.Services.Service_classes;
using Order_Management_System.Tests.Support;

namespace Order_Management_System.Tests.Unit
{
    public class OrderServiceTests : IDisposable
    {
        private const string UserId = "user-1";
        private const string CustomerEmail = "customer1@test.local";

        private readonly SqliteTestDatabase _db = new();
        private readonly FakeEmailService _email = new();

        public void Dispose() => _db.Dispose();

        private OrderService CreateService(IEnumerable<IPaymentStrategy>? strategies = null)
        {
            var context = _db.CreateContext();
            var payment = new PaymentService(strategies ?? new IPaymentStrategy[]
            {
                new CashOnDeliveryPayment(), new CreditCardPayment(), new WalletPayment()
            });

            return new OrderService(
                new OrderRepo(context),
                new ProductRepo(context),
                new CustomerRepository(context),
                payment,
                _email,
                NullLogger<OrderService>.Instance);
        }

        private static orderDto Request(PaymentMethodType? method, params (int ProductId, int Quantity)[] lines) => new()
        {
            PaymentMethod = method,
            Items = lines.Select(l => new CreateOrderItemDto { ProductId = l.ProductId, Quantity = l.Quantity }).ToList()
        };

        private int CountOrders()
        {
            using var db = _db.CreateContext();
            return db.Order.Count();
        }

        private int CountInvoices()
        {
            using var db = _db.CreateContext();
            return db.Invoices.Count();
        }

        // ---------- creation: happy paths ----------

        [Fact]
        public async Task Stock_10_request_7_succeeds_and_stock_becomes_3()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            var result = await CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, 7)));

            Assert.Equal(70m, result.TotalAmount);
            Assert.Equal(0m, result.DiscountTotal);
            Assert.Equal("pending", result.Status);
            Assert.Single(result.Items);
            Assert.Equal(7, result.Items[0].Quantity);
            Assert.NotNull(result.InvoiceId);
            Assert.Equal(3, _db.StockOf(item.product_id));
            Assert.Equal(1, CountOrders());
            Assert.Equal(1, CountInvoices());
        }

        [Fact]
        public async Task Total_discount_and_invoice_are_calculated_and_persisted_by_the_server()
        {
            var customer = _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Lamp", 50m, 10);

            var result = await CreateService().Create_Order(UserId, Request(PaymentMethodType.CreditCard, (item.product_id, 5)));

            Assert.Equal(250m, result.Subtotal);
            Assert.Equal(25m, result.DiscountTotal);
            Assert.Equal(225m, result.TotalAmount);
            Assert.Equal(customer.Customer_id, result.CustomerId);

            using var db = _db.CreateContext();
            var order = db.Order.Include(o => o.items).Include(o => o.invoice).Single();
            Assert.Equal(225m, order.Total_Amount);
            Assert.Equal(PaymentMethodType.CreditCard, order.PaymentMethod);
            Assert.Equal(50m, order.items.Single().UnitPrice);   // price at purchase time
            Assert.Equal(25m, order.items.Single().Discount);
            Assert.Equal(225m, order.invoice.Single().TotalAmount);
        }

        [Fact]
        public async Task Line_discounts_of_a_multi_item_order_add_up_to_the_order_discount()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var a = _db.AddProduct("A", 10.01m, 100);
            var b = _db.AddProduct("B", 20.02m, 100);
            var c = _db.AddProduct("C", 170.03m, 100);

            var result = await CreateService().Create_Order(UserId,
                Request(PaymentMethodType.Wallet, (a.product_id, 1), (b.product_id, 1), (c.product_id, 1)));

            Assert.Equal(200.06m, result.Subtotal);
            Assert.Equal(20.01m, result.DiscountTotal);
            Assert.Equal(180.05m, result.TotalAmount);
            Assert.Equal(result.DiscountTotal, result.Items.Sum(i => i.Discount));
            Assert.Equal(result.TotalAmount, result.Items.Sum(i => i.LineTotal));
        }

        [Fact]
        public async Task Duplicate_product_lines_are_aggregated()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            var result = await CreateService().Create_Order(UserId,
                Request(PaymentMethodType.CashOnDelivery, (item.product_id, 3), (item.product_id, 4)));

            Assert.Single(result.Items);
            Assert.Equal(7, result.Items[0].Quantity);
            Assert.Equal(3, _db.StockOf(item.product_id));
        }

        // ---------- creation: rejected requests ----------

        [Fact]
        public async Task Stock_3_request_4_is_rejected_and_nothing_is_persisted()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 3);

            await Assert.ThrowsAsync<ConflictException>(() =>
                CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, 4))));

            Assert.Equal(3, _db.StockOf(item.product_id));
            Assert.Equal(0, CountOrders());
            Assert.Equal(0, CountInvoices());
        }

        [Fact]
        public async Task Two_lines_of_6_with_stock_10_are_aggregated_and_rejected()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            await Assert.ThrowsAsync<ConflictException>(() =>
                CreateService().Create_Order(UserId,
                    Request(PaymentMethodType.CashOnDelivery, (item.product_id, 6), (item.product_id, 6))));

            Assert.Equal(10, _db.StockOf(item.product_id));
            Assert.Equal(0, CountOrders());
        }

        [Fact]
        public async Task One_failing_line_leaves_the_other_products_untouched()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var enough = _db.AddProduct("Enough", 10m, 10);
            var tooFew = _db.AddProduct("TooFew", 10m, 1);

            await Assert.ThrowsAsync<ConflictException>(() =>
                CreateService().Create_Order(UserId,
                    Request(PaymentMethodType.CashOnDelivery, (enough.product_id, 5), (tooFew.product_id, 2))));

            Assert.Equal(10, _db.StockOf(enough.product_id));
            Assert.Equal(1, _db.StockOf(tooFew.product_id));
            Assert.Equal(0, CountOrders());
        }

        [Fact]
        public async Task Empty_item_list_is_rejected()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            await Assert.ThrowsAsync<BadRequestException>(() =>
                CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task Non_positive_quantity_is_rejected(int quantity)
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            await Assert.ThrowsAsync<BadRequestException>(() =>
                CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, quantity))));
            Assert.Equal(10, _db.StockOf(item.product_id));
        }

        [Fact]
        public async Task Invalid_product_id_is_rejected()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            await Assert.ThrowsAsync<BadRequestException>(() =>
                CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (0, 1))));
        }

        [Fact]
        public async Task Missing_product_is_not_found()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            await Assert.ThrowsAsync<NotFoundException>(() =>
                CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (9999, 1))));
        }

        [Fact]
        public async Task Missing_or_undefined_payment_method_is_rejected()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            await Assert.ThrowsAsync<BadRequestException>(() =>
                CreateService().Create_Order(UserId, Request(null, (item.product_id, 1))));
            await Assert.ThrowsAsync<BadRequestException>(() =>
                CreateService().Create_Order(UserId, Request((PaymentMethodType)99, (item.product_id, 1))));
            Assert.Equal(10, _db.StockOf(item.product_id));
        }

        [Fact]
        public async Task Payment_method_without_a_strategy_is_rejected()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            // only cash is supported in this service instance
            var service = CreateService(new IPaymentStrategy[] { new CashOnDeliveryPayment() });

            await Assert.ThrowsAsync<BadRequestException>(() =>
                service.Create_Order(UserId, Request(PaymentMethodType.Wallet, (item.product_id, 1))));
            Assert.Equal(10, _db.StockOf(item.product_id));
        }

        [Fact]
        public async Task Failed_payment_leaves_no_order_invoice_or_stock_change()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            var service = CreateService(new IPaymentStrategy[] { new FailingCardPayment() });

            var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
                service.Create_Order(UserId, Request(PaymentMethodType.CreditCard, (item.product_id, 2))));

            Assert.Contains("Payment failed", ex.Message);
            Assert.Equal(10, _db.StockOf(item.product_id));
            Assert.Equal(0, CountOrders());
            Assert.Equal(0, CountInvoices());
        }

        [Fact]
        public async Task User_without_customer_profile_cannot_order()
        {
            var item = _db.AddProduct("Pen", 10m, 10);
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                CreateService().Create_Order("nobody", Request(PaymentMethodType.CashOnDelivery, (item.product_id, 1))));
        }

        [Fact]
        public async Task Inactive_customer_cannot_order()
        {
            _db.AddCustomer(UserId, CustomerEmail, isActive: false);
            var item = _db.AddProduct("Pen", 10m, 10);
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, 1))));
        }

        // ---------- concurrency ----------

        [Fact]
        public async Task Stock_is_a_concurrency_token_so_two_orders_of_7_cannot_both_win()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);

            // second "request" reads the product before the first one commits
            using var slowContext = _db.CreateContext();
            var stale = await slowContext.Product.SingleAsync(p => p.product_id == item.product_id);

            await CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, 7)));

            stale.Stock -= 7;   // would leave -4 without protection
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => slowContext.SaveChangesAsync());

            Assert.Equal(3, _db.StockOf(item.product_id));
        }

        // ---------- reading orders / ownership ----------

        [Fact]
        public async Task Owner_and_admin_can_read_an_order_but_other_customers_cannot()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            _db.AddCustomer("user-2", "customer2@test.local");
            var item = _db.AddProduct("Pen", 10m, 10);
            var created = await CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, 1)));

            var asOwner = await CreateService().Get_Order_Byid(created.OrderId, UserId, false);
            Assert.Single(asOwner.Items);

            var asAdmin = await CreateService().Get_Order_Byid(created.OrderId, "admin-id", true);
            Assert.Equal(created.OrderId, asAdmin.OrderId);

            await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().Get_Order_Byid(created.OrderId, "user-2", false));
            await Assert.ThrowsAsync<NotFoundException>(() => CreateService().Get_Order_Byid(12345, UserId, false));
        }

        // ---------- status + e-mail ----------

        private async Task<int> NewPendingOrderAsync()
        {
            _db.AddCustomer(UserId, CustomerEmail);
            var item = _db.AddProduct("Pen", 10m, 10);
            var created = await CreateService().Create_Order(UserId, Request(PaymentMethodType.CashOnDelivery, (item.product_id, 1)));
            return created.OrderId;
        }

        [Fact]
        public async Task Valid_status_change_is_saved_and_the_customer_is_emailed_once()
        {
            var orderId = await NewPendingOrderAsync();

            var result = await CreateService().Update_Order_Status(orderId, Status.Delivered);

            Assert.Equal("Delivered", result.Status);
            using (var db = _db.CreateContext())
                Assert.Equal(Status.Delivered, db.Order.Single().status);

            Assert.Equal(1, _email.CountTo(CustomerEmail));
        }

        [Fact]
        public async Task Setting_the_same_status_sends_no_email()
        {
            var orderId = await NewPendingOrderAsync();

            await CreateService().Update_Order_Status(orderId, Status.pending);

            Assert.Equal(0, _email.CountTo(CustomerEmail));
        }

        [Fact]
        public async Task Invalid_transition_is_a_conflict_and_sends_no_email()
        {
            var orderId = await NewPendingOrderAsync();
            await CreateService().Update_Order_Status(orderId, Status.Delivered);
            Assert.Equal(1, _email.CountTo(CustomerEmail));

            await Assert.ThrowsAsync<ConflictException>(() => CreateService().Update_Order_Status(orderId, Status.Cancelled));

            Assert.Equal(1, _email.CountTo(CustomerEmail));
            using var db = _db.CreateContext();
            Assert.Equal(Status.Delivered, db.Order.Single().status);
        }

        [Fact]
        public async Task Unknown_order_and_undefined_status_are_rejected()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => CreateService().Update_Order_Status(404, Status.Delivered));
            await Assert.ThrowsAsync<BadRequestException>(() => CreateService().Update_Order_Status(1, (Status)42));
        }

        [Fact]
        public async Task A_failing_email_does_not_undo_the_status_change()
        {
            var orderId = await NewPendingOrderAsync();
            _email.ThrowOnSend = true;

            var result = await CreateService().Update_Order_Status(orderId, Status.Cancelled);

            Assert.Equal("Cancelled", result.Status);
            using var db = _db.CreateContext();
            Assert.Equal(Status.Cancelled, db.Order.Single().status);
        }

        private sealed class FailingCardPayment : IPaymentStrategy
        {
            public PaymentMethodType Method => PaymentMethodType.CreditCard;
            public PaymentResult Pay(decimal amount) => new(false, "card declined");
        }
    }
}
