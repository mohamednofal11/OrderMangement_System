using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Order_Management_System.Entity;

namespace Order_Management_System.Context
{
    public class context : IdentityDbContext<Application_user>
    {
        public DbSet<Order> Order {  get; set; }
        public DbSet<OrderItem> Order_Item {  get; set; }
        public DbSet<Invoice> Invoices {  get; set; }
        public DbSet<Customer> Customer {  get; set; }
        public DbSet<product> Product{  get; set; }

        public context(DbContextOptions<context> options) : base(options)
        {


        }
        protected override void OnModelCreating(ModelBuilder builder)
        {
           
            builder.ApplyConfigurationsFromAssembly(typeof(context).Assembly);
            base.OnModelCreating(builder);
        }

    }
}
