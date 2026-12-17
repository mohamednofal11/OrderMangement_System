using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Order_Management_System.Tests.Support
{
    public record RegisteredCustomer(string Email, int CustomerId, string Token, HttpClient Client);

    /// <summary>Small helpers shared by the integration tests.</summary>
    public static class ApiHelper
    {
        public static string NewEmail() => $"user_{Guid.NewGuid():N}@test.local";

        public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
        {
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        public static HttpClient WithToken(this OmsWebApplicationFactory factory, string token)
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        public static async Task<string> LoginAsync(OmsWebApplicationFactory factory, string email, string password)
        {
            using var client = factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/users/login", new { email, password });
            response.EnsureSuccessStatusCode();
            var json = await response.ReadJsonAsync();
            return json.GetProperty("token").GetString()!;
        }

        public static async Task<HttpClient> AdminClientAsync(this OmsWebApplicationFactory factory)
        {
            var token = await LoginAsync(factory, OmsWebApplicationFactory.AdminEmail, OmsWebApplicationFactory.AdminPassword);
            return factory.WithToken(token);
        }

        public static async Task<RegisteredCustomer> RegisterCustomerAsync(this OmsWebApplicationFactory factory, string? email = null)
        {
            email ??= NewEmail();
            using var anonymous = factory.CreateClient();
            var response = await anonymous.PostAsJsonAsync("/api/users/register", new
            {
                userName = "Test Customer",
                email,
                password = OmsWebApplicationFactory.CustomerPassword,
                confirmPassword = OmsWebApplicationFactory.CustomerPassword
            });
            response.EnsureSuccessStatusCode();
            var customerId = (await response.ReadJsonAsync()).GetProperty("customerId").GetInt32();

            var token = await LoginAsync(factory, email, OmsWebApplicationFactory.CustomerPassword);
            return new RegisteredCustomer(email, customerId, token, factory.WithToken(token));
        }

        public static async Task<int> CreateProductAsync(HttpClient admin, string name, decimal price, int stock)
        {
            var response = await admin.PostAsJsonAsync("/api/products", new
            {
                product_name = name,
                product_price = price,
                stock
            });
            response.EnsureSuccessStatusCode();
            return (await response.ReadJsonAsync()).GetProperty("product_id").GetInt32();
        }

        public static async Task<int> StockOfAsync(HttpClient client, int productId)
        {
            var json = await (await client.GetAsync($"/api/products/{productId}")).ReadJsonAsync();
            return json.GetProperty("stock").GetInt32();
        }

        public static object OrderBody(string paymentMethod, params (int ProductId, int Quantity)[] lines) => new
        {
            paymentMethod,
            items = lines.Select(l => new { productId = l.ProductId, quantity = l.Quantity }).ToArray()
        };
    }
}
