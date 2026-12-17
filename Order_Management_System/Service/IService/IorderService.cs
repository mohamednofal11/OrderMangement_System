using Order_Management_System.DTO;
using Order_Management_System.Entity;

namespace Order_Management_System.Services.Service_Interfaces
{
    public interface IOrderService
    {
        /// <summary>Creates an order for the customer that belongs to <paramref name="userId"/>.</summary>
        Task<OrderDetailsDto> Create_Order(string userId, orderDto order);

        Task<List<ordersummaryDto>> Get_All_Orders();

        /// <summary>Returns the order with its items; non-admins may only read their own orders (403 otherwise).</summary>
        Task<OrderDetailsDto> Get_Order_Byid(int id, string userId, bool isAdmin);

        Task<ordersummaryDto> Update_Order_Status(int id, Status status, CancellationToken cancellationToken = default);
    }
}
