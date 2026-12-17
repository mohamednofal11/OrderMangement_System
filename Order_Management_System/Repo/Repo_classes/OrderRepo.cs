using Microsoft.EntityFrameworkCore;
using Order_Management_System.Context;
using Order_Management_System.DTO;
using Order_Management_System.Entity;
using Order_Management_System.Repo.Repo_Interfaces;

namespace Order_Management_System.Repo.Repo_classes
{
    public class OrderRepo : Iorderrepo
    {
        private readonly context _context;

        public OrderRepo(context dpcontext)
        {
            _context = dpcontext;
        }

        public async Task<Order> Create_Order(Order order)
        {
            ArgumentNullException.ThrowIfNull(order);
            await _context.Order.AddAsync(order);
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<List<ordersummaryDto>> Get_All_Orders()
        {
            var rows = await _context.Order
                .AsNoTracking()
                .OrderBy(o => o.order_id)
                .Select(o => new
                {
                    o.order_id,
                    CustomerName = o.customer.Name,
                    o.Total_Amount,
                    o.status,
                    o.order_date
                })
                .ToListAsync();

            return rows.Select(o => new ordersummaryDto
            {
                OrderId = o.order_id,
                CustomerName = o.CustomerName,
                TotalAmount = o.Total_Amount,
                Status = o.status.ToString(),
                CreatedAt = o.order_date
            }).ToList();
        }

        public async Task<Order?> Get_Order_WithDetails(int id)
        {
            return await _context.Order
                .AsNoTracking()
                .Include(o => o.customer)
                .Include(o => o.invoice)
                .Include(o => o.items).ThenInclude(i => i.product)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o => o.order_id == id);
        }

        public async Task<Order?> Get_Order_ForUpdate(int id)
        {
            return await _context.Order
                .Include(o => o.customer).ThenInclude(c => c.User)
                .FirstOrDefaultAsync(o => o.order_id == id);
        }

        public Task SaveChangesAsync()
        {
            return _context.SaveChangesAsync();
        }
    }
}
