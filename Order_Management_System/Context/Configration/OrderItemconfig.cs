using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order_Management_System.Entity;

namespace Order_Management_System.Context.Configration
{
    public class OrderItemconfig : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.HasKey(o => o.OrderItemId);
            builder.Property(o => o.UnitPrice).HasColumnType("decimal(18,2)");
            builder.Property(o => o.Discount).HasColumnType("decimal(18,2)");
            builder.HasOne(o => o.product)
                   .WithMany(p => p.orderitems)
                   .HasForeignKey(o => o.product_id)
                   .HasConstraintName("Product_ID")
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
