using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.Assist.interfaces_service;
using Order_Management_System.DTO;
using Order_Management_System.DTOs.Customer;
using Order_Management_System.Security;

namespace Order_Management_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomersController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        /// <summary>Creates a customer account (same workflow as POST /api/users/register).</summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<CustomerResponseDto>> Create([FromBody] CreateCustomerRequest request)
        {
            var created = await _customerService.CreateCustomerAsync(request);
            return StatusCode(StatusCodes.Status201Created, created);
        }

        /// <summary>Order history of a customer. Owner or Admin only.</summary>
        [HttpGet("{id:int}/orders")]
        public async Task<ActionResult<List<ordersummaryDto>>> GetOrders(int id)
        {
            var orders = await _customerService.GetOrdersAsync(id, User.GetRequiredUserId(), User.IsAdmin());
            return Ok(orders);
        }
    }
}
