using System.ComponentModel.DataAnnotations;

namespace Order_Management_System.Entity
{
    public class product
    {
        [Key]
        public int product_id { get; set; }

        public string product_name { get; set; } = string.Empty;

        public decimal product_price { get; set; }

        public int Stock { get; set; }

        public List<OrderItem> orderitems { get; set; } = new();
    }
}
