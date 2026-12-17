using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order_Management_System.Entity;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(c => c.Customer_id);

        builder.HasOne(c => c.User)
               .WithOne()
               .HasForeignKey<Customer>(c => c.UserId)
               .HasConstraintName("FK_Customers_Users_UserId")
               .OnDelete(DeleteBehavior.Restrict);

        // every user has at most one customer profile
        builder.HasIndex(c => c.UserId)
               .IsUnique()
               .HasFilter("[UserId] IS NOT NULL");
    }
}
