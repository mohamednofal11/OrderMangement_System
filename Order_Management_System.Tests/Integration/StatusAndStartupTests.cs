using System.Net;
using System.Net.Http.Json;
using Order_Management_System.Tests.Support;

namespace Order_Management_System.Tests.Integration
{
    public class StatusAndStartupTests : IClassFixture<OmsWebApplicationFactory>
    {
        private readonly OmsWebApplicationFactory _factory;

        public StatusAndStartupTests(OmsWebApplicationFactory factory) => _factory = factory;

        // ---------- order status + e-mail ----------

        private async Task<(HttpClient Admin, RegisteredCustomer Customer, int OrderId)> NewOrderAsync()
        {
            var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Mail item", 10m, 10);
            var customer = await _factory.RegisterCustomerAsync();
            var created = await customer.Client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("CashOnDelivery", (productId, 1)));
            created.EnsureSuccessStatusCode();
            return (admin, customer, (await created.ReadJsonAsync()).GetProperty("orderId").GetInt32());
        }

        [Fact]
        public async Task Status_change_is_saved_and_the_customer_gets_exactly_one_email()
        {
            var (admin, customer, orderId) = await NewOrderAsync();
            using var _ = admin;

            var response = await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivered" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Delivered", (await response.ReadJsonAsync()).GetProperty("status").GetString());
            Assert.Equal(1, _factory.Email.CountTo(customer.Email));

            // same status again: still 200, but no new e-mail
            var again = await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivered" });
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            Assert.Equal(1, _factory.Email.CountTo(customer.Email));

            // the change is persisted
            var details = await (await customer.Client.GetAsync($"/api/orders/{orderId}")).ReadJsonAsync();
            Assert.Equal("Delivered", details.GetProperty("status").GetString());
        }

        [Fact]
        public async Task Invalid_transition_is_409_and_unknown_inputs_are_404_or_400()
        {
            var (admin, customer, orderId) = await NewOrderAsync();
            using var _ = admin;

            Assert.Equal(HttpStatusCode.OK,
                (await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Cancelled" })).StatusCode);
            var before = _factory.Email.CountTo(customer.Email);

            Assert.Equal(HttpStatusCode.Conflict,
                (await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivered" })).StatusCode);
            Assert.Equal(before, _factory.Email.CountTo(customer.Email));

            Assert.Equal(HttpStatusCode.NotFound,
                (await admin.PutAsJsonAsync("/api/orders/987654/status", new { status = "Delivered" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Shipped" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await admin.PutAsJsonAsync($"/api/orders/{orderId}/status", new { })).StatusCode);
        }

        // ---------- startup: fresh database, roles, registration ----------

        [Fact]
        public async Task Fresh_database_has_the_roles_and_a_working_admin_account()
        {
            using var admin = await _factory.AdminClientAsync();
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/orders")).StatusCode);
        }

        [Fact]
        public async Task Register_then_login_gives_a_customer_who_can_order()
        {
            using var admin = await _factory.AdminClientAsync();
            var productId = await ApiHelper.CreateProductAsync(admin, "Starter", 10m, 5);

            var customer = await _factory.RegisterCustomerAsync();   // register + login
            var order = await customer.Client.PostAsJsonAsync("/api/orders", ApiHelper.OrderBody("Wallet", (productId, 1)));
            Assert.Equal(HttpStatusCode.Created, order.StatusCode);
        }

        [Fact]
        public async Task Registration_validates_its_input()
        {
            using var anonymous = _factory.CreateClient();
            var email = ApiHelper.NewEmail();

            // password confirmation does not match
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsJsonAsync("/api/users/register", new
            {
                userName = "Someone", email, password = "Passw0rd!", confirmPassword = "Different1!"
            })).StatusCode);

            // password too weak for the Identity policy
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsJsonAsync("/api/users/register", new
            {
                userName = "Someone", email, password = "weakpassword", confirmPassword = "weakpassword"
            })).StatusCode);

            // invalid e-mail
            Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsJsonAsync("/api/users/register", new
            {
                userName = "Someone", email = "not-an-email", password = "Passw0rd!", confirmPassword = "Passw0rd!"
            })).StatusCode);
        }

        [Fact]
        public async Task Duplicate_email_is_409()
        {
            var first = await _factory.RegisterCustomerAsync();

            using var anonymous = _factory.CreateClient();
            var response = await anonymous.PostAsJsonAsync("/api/users/register", new
            {
                userName = "Copy",
                email = first.Email,
                password = OmsWebApplicationFactory.CustomerPassword,
                confirmPassword = OmsWebApplicationFactory.CustomerPassword
            });
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Login_with_wrong_credentials_is_401()
        {
            var customer = await _factory.RegisterCustomerAsync();
            using var anonymous = _factory.CreateClient();

            Assert.Equal(HttpStatusCode.Unauthorized,
                (await anonymous.PostAsJsonAsync("/api/users/login", new { email = customer.Email, password = "WrongPassw0rd!" })).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await anonymous.PostAsJsonAsync("/api/users/login", new { email = "nobody@test.local", password = "Passw0rd!" })).StatusCode);
        }

        [Fact]
        public async Task Customers_endpoint_creates_the_same_kind_of_account()
        {
            var email = ApiHelper.NewEmail();
            using var anonymous = _factory.CreateClient();
            var response = await anonymous.PostAsJsonAsync("/api/customers", new
            {
                name = "Created Via Customers",
                email,
                password = OmsWebApplicationFactory.CustomerPassword,
                phoneNumber = "+201001234567",
                address = "1 Test Street",
                city = "Cairo"
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var token = await ApiHelper.LoginAsync(_factory, email, OmsWebApplicationFactory.CustomerPassword);
            using var client = _factory.WithToken(token);
            var id = (await response.ReadJsonAsync()).GetProperty("customerId").GetInt32();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/customers/{id}/orders")).StatusCode);
        }
    }
}
