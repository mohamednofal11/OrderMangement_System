using System.Net;
using System.Net.Http.Json;
using Order_Management_System.Tests.Support;

namespace Order_Management_System.Tests.Integration
{
    public class OrderApiTests : IClassFixture<OmsWebApplicationFactory>
    {
        private readonly OmsWebApplicationFactory _factory;

        public OrderApiTests(OmsWebApplicationFactory factory) => _factory = factory;

        [Fact]
        public async Task Order_flow_creates_items_invoice_total_and_reduces_stock()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Lamp", 50m, 10);
            var customer = await _factory.RegisterCustomerAsync();

            var response = await customer.Client.PostAsJsonAsync("/api/orders",
                ApiHelper.OrderBody("CreditCard", (productId, 5)));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var order = await response.ReadJsonAsync();
            Assert.Equal(250m, order.GetProperty("subtotal").GetDecimal());
            Assert.Equal(25m, order.GetProperty("discountTotal").GetDecimal());
            Assert.Equal(225m, order.GetProperty("totalAmount").GetDecimal());
            Assert.Equal("pending", order.GetProperty("status").GetString());
            Assert.Equal(1, order.GetProperty("items").GetArrayLength());
            Assert.Equal(customer.CustomerId, order.GetProperty("customerId").GetInt32());
            var orderId = order.GetProperty("orderId").GetInt32();
            var invoiceId = order.GetProperty("invoiceId").GetInt32();

            // stock was deducted
            Assert.Equal(5, await ApiHelper.StockOfAsync(customer.Client, productId));

            // GET returns the persisted order with its items
            var get = await (await customer.Client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
            Assert.Equal(225m, get.GetProperty("totalAmount").GetDecimal());
            Assert.Equal(5, get.GetProperty("items")[0].GetProperty("quantity").GetInt32());

            // the invoice exists with the final total
            var invoice = await (await admin.GetAsync($"/api/invoices/{invoiceId}")).ReadJsonAsync();
            Assert.Equal(225m, invoice.GetProperty("totalAmount").GetDecimal());
            Assert.Equal(orderId, invoice.GetProperty("orderId").GetInt32());
        }

        [Fact]
        public async Task Client_supplied_prices_and_customer_ids_are_ignored()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Cable", 10m, 10);
            var customer = await _factory.RegisterCustomerAsync();

            var response = await customer.Client.PostAsJsonAsync("/api/orders", new
            {
                customer_id = 9999,
                total_amount = 1,
                paymentMethod = "Wallet",
                items = new[] { new { productId, quantity = 2, unitPrice = 0.01m } }
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var order = await response.ReadJsonAsync();
            Assert.Equal(20m, order.GetProperty("totalAmount").GetDecimal());
            Assert.Equal(customer.CustomerId, order.GetProperty("customerId").GetInt32());
        }

        [Fact]
        public async Task Insufficient_stock_is_409_and_nothing_changes()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Rare", 10m, 3);
            var customer = await _factory.RegisterCustomerAsync();

            var response = await customer.Client.PostAsJsonAsync("/api/orders",
                ApiHelper.OrderBody("CashOnDelivery", (productId, 4)));

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal(3, await ApiHelper.StockOfAsync(customer.Client, productId));

            var history = await (await customer.Client.GetAsync($"/api/customers/{customer.CustomerId}/orders")).ReadJsonAsync();
            Assert.Equal(0, history.GetArrayLength());
        }

        [Fact]
        public async Task Two_lines_of_the_same_product_are_aggregated_before_the_stock_check()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Pair", 10m, 10);
            var customer = await _factory.RegisterCustomerAsync();

            var response = await customer.Client.PostAsJsonAsync("/api/orders",
                ApiHelper.OrderBody("CashOnDelivery", (productId, 6), (productId, 6)));

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal(10, await ApiHelper.StockOfAsync(customer.Client, productId));
        }

        [Fact]
        public async Task Invalid_orders_are_400_and_missing_products_are_404()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Thing", 10m, 10);
            var customer = await _factory.RegisterCustomerAsync();
            var client = customer.Client;

            // unsupported / undefined payment method
            var bitcoin = await client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Bitcoin", (productId, 1)));
            Assert.Equal(HttpStatusCode.BadRequest, bitcoin.StatusCode);
            var numeric = await client.PostAsJsonAsync("/api/orders", new { paymentMethod = 99, items = new[] { new { productId, quantity = 1 } } });
            Assert.Equal(HttpStatusCode.BadRequest, numeric.StatusCode);

            // missing payment method
            var noMethod = await client.PostAsJsonAsync("/api/orders", new { items = new[] { new { productId, quantity = 1 } } });
            Assert.Equal(HttpStatusCode.BadRequest, noMethod.StatusCode);

            // empty items
            var empty = await client.PostAsJsonAsync("/api/orders", new { paymentMethod = "Wallet", items = Array.Empty<object>() });
            Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

            // zero / negative quantity, bad product id
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (productId, 0)))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (productId, -2)))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (0, 1)))).StatusCode);

            // product that does not exist
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (987654, 1)))).StatusCode);

            Assert.Equal(10, await ApiHelper.StockOfAsync(client, productId));
        }

        [Fact]
        public async Task Errors_use_the_problem_details_format()
        {
            using var admin = await _factory.AdminClientAsync();
            var response = await admin.GetAsync("/api/products/987654");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var json = await response.ReadJsonAsync();
            Assert.Equal(404, json.GetProperty("status").GetInt32());
            Assert.True(json.TryGetProperty("detail", out _));
        }

        [Fact]
        public async Task Missing_invoice_is_404()
        {
            using var admin = await _factory.AdminClientAsync();
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/invoices/987654")).StatusCode);
        }

        [Fact]
        public async Task Admin_accounts_cannot_place_orders()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Admin buy", 10m, 10);

            var response = await admin.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (productId, 1)));
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
