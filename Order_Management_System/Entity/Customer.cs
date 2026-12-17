using System.ComponentModel.DataAnnotations.Schema;

namespace Order_Management_System.Entity
{
    public class Customer
    {
        public int Customer_id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? City { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(User))]
        public string? UserId { get; set; }
        public Application_user? User { get; set; }

        public List<Order> orders { get; set; } = new();
    }
}
