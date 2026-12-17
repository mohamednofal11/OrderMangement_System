using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Order_Management_System.DTO;
using Order_Management_System.Security;
using Order_Management_System.Services.Service_Interfaces;

namespace Order_Management_System.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        /// <summary>Places an order for the logged-in customer. Prices and discount are calculated by the server.</summary>
        [HttpPost]
        [Authorize(Roles = RoleNames.Customer)]
        public async Task<ActionResult<OrderDetailsDto>> Create([FromBody] orderDto order)
        {
            var created = await _orderService.Create_Order(User.GetRequiredUserId(), order);
            return CreatedAtAction(nameof(GetById), new { id = created.OrderId }, created);
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<ActionResult<List<ordersummaryDto>>> GetAll()
        {
            return Ok(await _orderService.Get_All_Orders());
        }

        /// <summary>Order details with items. Owner or Admin only.</summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDetailsDto>> GetById(int id)
        {
            var order = await _orderService.Get_Order_Byid(id, User.GetRequiredUserId(), User.IsAdmin());
            return Ok(order);
        }

        /// <summary>Changes the status (pending to Delivered or Cancelled). Admin only; the customer is e-mailed.</summary>
        [HttpPut("{id:int}/status")]
        [Authorize(Roles = RoleNames.Admin)]
        public async Task<ActionResult<ordersummaryDto>> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto request, CancellationToken cancellationToken)
        {
            var updated = await _orderService.Update_Order_Status(id, request.Status!.Value, cancellationToken);
            return Ok(updated);
        }
    }
}
