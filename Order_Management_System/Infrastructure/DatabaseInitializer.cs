using Microsoft.EntityFrameworkCore;
using Order_Management_System.Context;
using Order_Management_System.Security;

namespace Order_Management_System.Infrastructure
{
    /// <summary>
    /// Runs once when the host starts: validates the required configuration, creates/updates the
    /// database, then seeds roles (and the optional admin). It is a hosted service so that the
    /// application only starts accepting requests after the database is ready.
    /// </summary>
    public class DatabaseInitializer : IHostedService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public DatabaseInitializer(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var services = scope.ServiceProvider;

            // fail fast when the JWT configuration is incomplete
            JwtSettings.From(services.GetRequiredService<IConfiguration>());

            var database = services.GetRequiredService<context>();
            var provider = services.GetRequiredService<IDatabaseProvider>();

            if (provider.UseMigrations)
                await database.Database.MigrateAsync(cancellationToken);
            else
                await database.Database.EnsureCreatedAsync(cancellationToken);

            await IdentitySeeder.SeedAsync(services);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
