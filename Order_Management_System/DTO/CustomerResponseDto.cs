namespace Order_Management_System.DTOs.Customer
{
    public class CustomerResponseDto
    {
        public int CustomerId { get; set; }
        public string? UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? City { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }
}