using System.ComponentModel.DataAnnotations.Schema;

namespace Order_Management_System.Entity
{
    public class OrderItem
    {
        public int OrderItemId { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        /// <summary>Share of the order-level discount allocated to this line.</summary>
        public decimal Discount { get; set; }

        [ForeignKey("order")]
        public int order_id { get; set; }

        public Order order { get; set; } = null!;

        [ForeignKey("product")]
        public int product_id { get; set; }

        public product product { get; set; } = null!;
    }
}
