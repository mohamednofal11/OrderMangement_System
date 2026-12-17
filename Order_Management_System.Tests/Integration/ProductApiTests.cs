using System.Net;
using System.Net.Http.Json;
using Order_Management_System.Tests.Support;

namespace Order_Management_System.Tests.Integration
{
    public class ProductApiTests : IClassFixture<OmsWebApplicationFactory>
    {
        private readonly OmsWebApplicationFactory _factory;

        public ProductApiTests(OmsWebApplicationFactory factory) => _factory = factory;

        [Fact]
        public async Task Post_then_get_returns_the_persisted_product()
        {
            using var admin = await _factory.AdminClientAsync();

            var response = await admin.PostAsJsonAsync("/api/products", new { product_name = "Keyboard", product_price = 49.99m, stock = 12 });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var id = (await response.ReadJsonAsync()).GetProperty("product_id").GetInt32();
            Assert.True(id > 0);

            // read it back with a brand-new anonymous client / request
            using var anonymous = _factory.CreateClient();
            var get = await anonymous.GetAsync($"/api/products/{id}");
            Assert.Equal(HttpStatusCode.OK, get.StatusCode);
            var json = await get.ReadJsonAsync();
            Assert.Equal("Keyboard", json.GetProperty("product_name").GetString());
            Assert.Equal(49.99m, json.GetProperty("product_price").GetDecimal());
            Assert.Equal(12, json.GetProperty("stock").GetInt32());
        }

        [Fact]
        public async Task Put_changes_are_visible_on_the_next_get()
        {
            using var admin = await _factory.AdminClientAsync();
            var id = await ApiHelper.CreateProductAsync(admin, "Mouse", 20m, 5);

            var put = await admin.PutAsJsonAsync($"/api/products/{id}", new { product_name = "Mouse Pro", product_price = 35.50m, stock = 9 });
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);

            using var anonymous = _factory.CreateClient();
            var json = await (await anonymous.GetAsync($"/api/products/{id}")).ReadJsonAsync();
            Assert.Equal("Mouse Pro", json.GetProperty("product_name").GetString());
            Assert.Equal(35.50m, json.GetProperty("product_price").GetDecimal());
            Assert.Equal(9, json.GetProperty("stock").GetInt32());
        }

        [Theory]
        [InlineData("Bad", 10, -1)]      // negative stock
        [InlineData("Bad", 0, 1)]        // price must be positive
        [InlineData("Bad", -5, 1)]       // negative price
        [InlineData("", 10, 1)]          // missing name
        public async Task Invalid_products_are_rejected_with_400(string name, double price, int stock)
        {
            using var admin = await _factory.AdminClientAsync();
            var response = await admin.PostAsJsonAsync("/api/products", new { product_name = name, product_price = price, stock });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task A_price_with_more_than_two_decimals_is_rejected()
        {
            using var admin = await _factory.AdminClientAsync();
            var response = await admin.PostAsJsonAsync("/api/products", new { product_name = "Odd", product_price = 1.234m, stock = 1 });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Malformed_json_is_a_400()
        {
            using var admin = await _factory.AdminClientAsync();
            var response = await admin.PostAsync("/api/products",
                new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Unknown_products_are_404_for_get_and_put()
        {
            using var admin = await _factory.AdminClientAsync();
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/products/987654")).StatusCode);

            var put = await admin.PutAsJsonAsync("/api/products/987654", new { product_name = "X", product_price = 1m, stock = 1 });
            Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        }

        [Fact]
        public async Task Only_admins_can_write_products()
        {
            var body = new { product_name = "X", product_price = 1m, stock = 1 };

            using var anonymous = _factory.CreateClient();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/products", body)).StatusCode);

            var customer = await _factory.RegisterCustomerAsync();
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.Client.PostAsJsonAsync("/api/products", body)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await customer.Client.PutAsJsonAsync("/api/products/1", body)).StatusCode);
        }
    }
}
