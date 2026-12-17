namespace Order_Management_System.DTO
{
    /// <summary>Full order response (items, discount, total, invoice). No entities or navigation cycles.</summary>
    public class OrderDetailsDto
    {
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DiscountTotal { get; set; }
        public decimal TotalAmount { get; set; }
        public int? InvoiceId { get; set; }
        public List<OrderItemDetailsDto> Items { get; set; } = new();
    }

    public class OrderItemDetailsDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineSubtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal LineTotal { get; set; }
    }
}
