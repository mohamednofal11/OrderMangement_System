using Order_Management_System.Entity;

namespace Order_Management_System.DTO
{
    public class InvoicesDTO
    {
        public int Invoic_id { get; set; }
        public int OrderId { get; set; }
        public DateTime InvoiceDate { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime order_date { get; set; }
        public Status status { get; set; }
        public PaymentMethodType PaymentMethod { get; set; }
    }
}
