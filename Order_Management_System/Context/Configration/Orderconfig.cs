using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order_Management_System.Entity;

namespace Order_Management_System.Context.Configration
{
    public class Orderconfig : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.HasKey(o => o.order_id);
            builder.Property(o => o.Total_Amount).HasColumnType("decimal(18,2)");
            builder.HasMany(o => o.items)
                   .WithOne(i => i.order)
                   .HasForeignKey(i => i.order_id)
                   .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(o => o.customer).WithMany(c => c.orders).OnDelete(DeleteBehavior.Restrict);
            builder.Property(o => o.status).HasColumnType("integer");
        }
    }
}
