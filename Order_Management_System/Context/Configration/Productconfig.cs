using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order_Management_System.Entity;

namespace Order_Management_System.Context.Configration
{
    public class Productconfig : IEntityTypeConfiguration<product>
    {
        public void Configure(EntityTypeBuilder<product> builder)
        {
            builder.HasKey(p => p.product_id);
            builder.Property(p => p.product_name).IsRequired().HasMaxLength(200);
            builder.Property(p => p.product_price).HasColumnType("decimal(18,2)");

            // Optimistic concurrency: two orders that read the same stock value can
            // not both deduct from it; the second SaveChanges fails and the API answers 409.
            builder.Property(p => p.Stock).IsConcurrencyToken();
        }
    }
}
