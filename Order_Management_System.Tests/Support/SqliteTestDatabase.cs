using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Order_Management_System.Context;
using Order_Management_System.Entity;

namespace Order_Management_System.Tests.Support
{
    /// <summary>One in-memory SQLite database per test; contexts created from it share the same data.</summary>
    public sealed class SqliteTestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;

        public SqliteTestDatabase()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            using var context = CreateContext();
            context.Database.EnsureCreated();
        }

        public context CreateContext()
        {
            var options = new DbContextOptionsBuilder<context>()
                .UseSqlite(_connection)
                .Options;
            return new context(options);
        }

        public Customer AddCustomer(string userId, string email, string name = "Test Customer", bool isActive = true)
        {
            using var db = CreateContext();
            db.Users.Add(new Application_user
            {
                Id = userId,
                UserName = email,
                NormalizedUserName = email.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant()
            });
            var customer = new Customer { Name = name, UserId = userId, IsActive = isActive };
            db.Customer.Add(customer);
            db.SaveChanges();
            return customer;
        }

        public product AddProduct(string name, decimal price, int stock)
        {
            using var db = CreateContext();
            var item = new product { product_name = name, product_price = price, Stock = stock };
            db.Product.Add(item);
            db.SaveChanges();
            return item;
        }

        public int StockOf(int productId)
        {
            using var db = CreateContext();
            return db.Product.AsNoTracking().Single(p => p.product_id == productId).Stock;
        }

        public void Dispose() => _connection.Dispose();
    }
}
