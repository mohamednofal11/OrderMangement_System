using System.Net;
using System.Net.Http.Json;
using Order_Management_System.Tests.Support;

namespace Order_Management_System.Tests.Integration
{
    public class SecurityTests : IClassFixture<OmsWebApplicationFactory>
    {
        private readonly OmsWebApplicationFactory _factory;

        public SecurityTests(OmsWebApplicationFactory factory) => _factory = factory;

        [Fact]
        public async Task Orders_list_is_401_anonymous_403_customer_200_admin()
        {
            using var anonymous = _factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/orders")).StatusCode);

            var customer = await _factory.RegisterCustomerAsync();
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.Client.GetAsync("/api/orders")).StatusCode);

            using var admin = await _factory.AdminClientAsync();
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/orders")).StatusCode);
        }

        [Fact]
        public async Task Invoices_are_admin_only()
        {
            using var anonymous = _factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/invoices")).StatusCode);

            var customer = await _factory.RegisterCustomerAsync();
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.Client.GetAsync("/api/invoices")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.Client.GetAsync("/api/invoices/1")).StatusCode);

            using var admin = await _factory.AdminClientAsync();
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/invoices")).StatusCode);
        }

        [Fact]
        public async Task A_customer_cannot_read_another_customers_order_or_history()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Private", 10m, 10);
            var userA = await _factory.RegisterCustomerAsync();
            var userB = await _factory.RegisterCustomerAsync();

            var created = await userA.Client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (productId, 1)));
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var orderId = (await created.ReadJsonAsync()).GetProperty("orderId").GetInt32();

            // order details
            Assert.Equal(HttpStatusCode.OK, (await userA.Client.GetAsync($"/api/orders/{orderId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await userB.Client.GetAsync($"/api/orders/{orderId}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/orders/{orderId}")).StatusCode);

            // order history
            Assert.Equal(HttpStatusCode.OK, (await userA.Client.GetAsync($"/api/customers/{userA.CustomerId}/orders")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await userB.Client.GetAsync($"/api/customers/{userA.CustomerId}/orders")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/customers/{userA.CustomerId}/orders")).StatusCode);

            using var anonymous = _factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/customers/{userA.CustomerId}/orders")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/orders/{orderId}")).StatusCode);

            // unknown customer: admin sees 404
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/customers/987654/orders")).StatusCode);
        }

        public static TheoryData<string> BadTokenKinds => new() { "expired", "wrong-key", "wrong-issuer", "wrong-audience" };

        [Theory]
        [MemberData(nameof(BadTokenKinds))]
        public async Task Invalid_tokens_are_rejected_with_401_even_when_they_claim_to_be_admin(string kind)
        {
            var key = OmsWebApplicationFactory.JwtKey;
            var issuer = OmsWebApplicationFactory.JwtIssuer;
            var audience = OmsWebApplicationFactory.JwtAudience;
            var expires = DateTime.UtcNow.AddHours(1);

            switch (kind)
            {
                case "expired": expires = DateTime.UtcNow.AddHours(-1); break;
                case "wrong-key": key = "a-completely-different-signing-key-0123456789"; break;
                case "wrong-issuer": issuer = "SomeoneElse"; break;
                case "wrong-audience": audience = "SomeoneElse"; break;
            }

            var token = TestTokens.Create(key, issuer, audience, expires, "Admin");
            using var client = _factory.WithToken(token);

            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/orders")).StatusCode);
        }

        [Fact]
        public async Task A_correctly_signed_token_is_accepted()
        {
            var token = TestTokens.Create(
                OmsWebApplicationFactory.JwtKey, OmsWebApplicationFactory.JwtIssuer,
                OmsWebApplicationFactory.JwtAudience, DateTime.UtcNow.AddHours(1), "Admin");
            using var client = _factory.WithToken(token);

            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/orders")).StatusCode);
        }

        [Fact]
        public async Task Public_registration_cannot_create_an_admin()
        {
            var email = ApiHelper.NewEmail();
            using var anonymous = _factory.CreateClient();
            var response = await anonymous.PostAsJsonAsync("/api/users/register", new
            {
                userName = "Sneaky",
                email,
                password = OmsWebApplicationFactory.CustomerPassword,
                confirmPassword = OmsWebApplicationFactory.CustomerPassword,
                role = "Admin",
                roles = new[] { "Admin" }
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var token = await ApiHelper.LoginAsync(_factory, email, OmsWebApplicationFactory.CustomerPassword);
            using var client = _factory.WithToken(token);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/orders")).StatusCode);
        }

        [Fact]
        public async Task Customers_cannot_change_order_status()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Status", 10m, 10);
            var customer = await _factory.RegisterCustomerAsync();
            var orderId = (await (await customer.Client.PostAsJsonAsync("/api/orders",
                ApiHelper.OrderBody("Wallet", (productId, 1)))).ReadJsonAsync()).GetProperty("orderId").GetInt32();

            using var anonymous = _factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await anonymous.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivered" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await customer.Client.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivered" })).StatusCode);
        }
    }
}
