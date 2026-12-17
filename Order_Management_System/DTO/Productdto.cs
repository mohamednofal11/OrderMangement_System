namespace Order_Management_System.DTO
{
    /// <summary>Product as returned by the API.</summary>
    public class Productdto
    {
        public int product_id { get; set; }
        public string product_name { get; set; } = string.Empty;
        public decimal product_price { get; set; }
        public int Stock { get; set; }
    }
}
