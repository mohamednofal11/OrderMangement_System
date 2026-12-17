using System.ComponentModel.DataAnnotations;
using Order_Management_System.Entity;

namespace Order_Management_System.DTO
{
    /// <summary>
    /// Request body for POST /api/orders. The customer comes from the JWT and every price is
    /// calculated on the server, so neither is accepted from the client.
    /// </summary>
    public class orderDto
    {
        [Required(ErrorMessage = "PaymentMethod is required (CashOnDelivery, CreditCard or Wallet).")]
        [EnumDataType(typeof(PaymentMethodType))]
        public PaymentMethodType? PaymentMethod { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "An order must contain at least one item.")]
        public List<CreateOrderItemDto> Items { get; set; } = new();
    }

    public class CreateOrderItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "ProductId must be a positive number.")]
        public int ProductId { get; set; }

        [Range(1, 100000, ErrorMessage = "Quantity must be between 1 and 100000.")]
        public int Quantity { get; set; }
    }
}
