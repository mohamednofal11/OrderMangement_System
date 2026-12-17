using Order_Management_System.DTO;
using Order_Management_System.Entity;

namespace Order_Management_System.Repo.Repo_Interfaces
{
    public interface Iorderrepo
    {
        Task<List<ordersummaryDto>> Get_All_Orders();

        /// <summary>Order with items, products, invoice and customer; not tracked. Null when missing.</summary>
        Task<Order?> Get_Order_WithDetails(int id);

        /// <summary>Tracked order including customer and the customer's user (for the e-mail address). Null when missing.</summary>
        Task<Order?> Get_Order_ForUpdate(int id);

        /// <summary>
        /// Adds the order (with its items and invoice) and calls SaveChanges once. Any tracked changes of the same
        /// context, such as the stock deduction, are persisted in the same atomic operation.
        /// </summary>
        Task<Order> Create_Order(Order order);

        Task SaveChangesAsync();
    }
}
