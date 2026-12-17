using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Order_Management_System.Infrastructure;
using Order_Management_System.Notifications;

namespace Order_Management_System.Tests.Support
{
    /// <summary>
    /// Starts the real application in memory: SQLite instead of SQL Server, a fake e-mail service,
    /// and test-only secrets. Every instance gets its own empty database.
    /// </summary>
    public class OmsWebApplicationFactory : WebApplicationFactory<Program>
    {
        public const string JwtKey = "integration-tests-only-signing-key-0123456789";
        public const string JwtIssuer = "OrderManagementAPI";
        public const string JwtAudience = "OrderManagementClient";
        public const string AdminEmail = "admin@test.local";
        public const string AdminPassword = "Adm1n!Passw0rd";
        public const string CustomerPassword = "Passw0rd!";

        private readonly SqliteConnection _keepAlive;
        private readonly string _connectionString;

        static OmsWebApplicationFactory()
        {
            // environment variables are read very early, so they work whatever the host-start order is
            Environment.SetEnvironmentVariable("Jwt__Key", JwtKey);
            Environment.SetEnvironmentVariable("Admin__Email", AdminEmail);
            Environment.SetEnvironmentVariable("Admin__Password", AdminPassword);
        }

        public OmsWebApplicationFactory()
        {
            _connectionString = $"Data Source=oms_{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

            // keeps the shared in-memory database alive while the factory exists
            _keepAlive = new SqliteConnection(_connectionString);
            _keepAlive.Open();
        }

        public FakeEmailService Email { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = _connectionString
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDatabaseProvider>();
                services.AddSingleton<IDatabaseProvider>(new SqliteDatabaseProvider());

                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(Email);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                _keepAlive.Dispose();
        }
    }
}
