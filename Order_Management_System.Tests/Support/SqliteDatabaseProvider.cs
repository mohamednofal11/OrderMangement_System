using Microsoft.EntityFrameworkCore;
using Order_Management_System.Infrastructure;

namespace Order_Management_System.Tests.Support
{
    /// <summary>Swaps SQL Server for SQLite in memory (a real relational engine, unlike EF InMemory).</summary>
    public class SqliteDatabaseProvider : IDatabaseProvider
    {
        public bool UseMigrations => false;

        public void Configure(DbContextOptionsBuilder options, string? connectionString)
        {
            options.UseSqlite(connectionString);
        }
    }
}
