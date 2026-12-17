using System.ComponentModel.DataAnnotations.Schema;

namespace Order_Management_System.Entity
{
    public class Invoice
    {
        public int Invoic_id { get; set; }

        public DateTime InvoiceDate { get; set; }

        public decimal TotalAmount { get; set; }

        [ForeignKey("order")]
        public int order_id { get; set; }

        public Order order { get; set; } = null!;
    }
}
