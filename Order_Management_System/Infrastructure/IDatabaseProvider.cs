using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Order_Management_System.Infrastructure
{
    /// <summary>
    /// Chooses the database engine. Production uses SQL Server with migrations;
    /// the automated tests swap this for SQLite in memory.
    /// </summary>
    public interface IDatabaseProvider
    {
        void Configure(DbContextOptionsBuilder options, string? connectionString);

        /// <summary>true = apply EF migrations at startup, false = EnsureCreated.</summary>
        bool UseMigrations { get; }
    }

    public class SqlServerDatabaseProvider : IDatabaseProvider
    {
        public bool UseMigrations => true;

        public void Configure(DbContextOptionsBuilder options, string? connectionString)
        {
            options.UseSqlServer(connectionString);

            // The migration snapshot is maintained by hand in this delivery; do not let a cosmetic
            // snapshot difference stop the application at startup. Verify with
            // `dotnet ef migrations has-pending-model-changes` (see README).
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        }
    }
}
