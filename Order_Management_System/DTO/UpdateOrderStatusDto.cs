using System.ComponentModel.DataAnnotations;
using Order_Management_System.Entity;

namespace Order_Management_System.DTO
{
    public class UpdateOrderStatusDto
    {
        [Required(ErrorMessage = "Status is required (pending, Delivered or Cancelled).")]
        [EnumDataType(typeof(Status))]
        public Status? Status { get; set; }
    }
}
