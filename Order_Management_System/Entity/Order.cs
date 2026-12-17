using System.ComponentModel.DataAnnotations.Schema;

namespace Order_Management_System.Entity
{
    public enum Status
    {
        pending,
        Delivered,
        Cancelled,
    }

    public enum PaymentMethodType
    {
        CashOnDelivery = 1,
        CreditCard = 2,
        Wallet = 3
    }

    public class Order
    {
        public int order_id { get; set; }

        public decimal Total_Amount { get; set; }

        public DateTime order_date { get; set; }

        public Status status { get; set; }

        public PaymentMethodType PaymentMethod { get; set; }

        [ForeignKey("customer")]
        public int Customer_id { get; set; }

        public List<Invoice> invoice { get; set; } = new();

        public Customer customer { get; set; } = null!;

        public List<OrderItem> items { get; set; } = new();
    }
}
