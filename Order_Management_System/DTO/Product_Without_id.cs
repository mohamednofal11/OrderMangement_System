using System.ComponentModel.DataAnnotations;

namespace Order_Management_System.DTO
{
    /// <summary>Request body for creating (POST) and updating (PUT) a product.</summary>
    public class Product_Without_id
    {
        [Required(ErrorMessage = "product_name is required.")]
        [StringLength(200, MinimumLength = 1)]
        public string product_name { get; set; } = string.Empty;

        [Range(0.01, 1000000.0, ErrorMessage = "product_price must be greater than 0 (max 1,000,000).")]
        public decimal product_price { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Stock cannot be negative.")]
        public int Stock { get; set; }
    }
}
