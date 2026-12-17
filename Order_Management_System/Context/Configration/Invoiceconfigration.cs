using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order_Management_System.Entity;

namespace Order_Management_System.Context.Configration
{
    public class Invoiceconfigration : IEntityTypeConfiguration<Invoice>
    {
        public void Configure(EntityTypeBuilder<Invoice> builder)
        {
            builder.HasKey(i => i.Invoic_id);
            builder.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");
            builder.HasOne(i => i.order).WithMany(o => o.invoice).OnDelete(DeleteBehavior.Restrict);

            // one invoice per order
            builder.HasIndex(i => i.order_id).IsUnique();
        }
    }
}
