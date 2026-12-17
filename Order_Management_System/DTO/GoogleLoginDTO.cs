using System.ComponentModel.DataAnnotations;

namespace Order_Management_System.DTOs
{
    public class GoogleLoginDTO
    {
        [Required]
        public string IdToken { get; set; } = string.Empty;
    }
}
