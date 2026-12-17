using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Order_Management_System.Assist.interfaces_service;
using Order_Management_System.Context;
using Order_Management_System.DTO;
using Order_Management_System.Entity;

namespace Order_Management_System.Repo.Repo_classes
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly context _context;

        public CustomerRepository(context dbContext)
        {
            _context = dbContext;
        }

        public async Task AddAsync(Customer customer)
        {
            await _context.Customer.AddAsync(customer);
        }

        public void Delete(Customer customer)
        {
            _context.Customer.Remove(customer);
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Customer
                .AnyAsync(c => c.User != null && c.User.Email == email);
        }

        public async Task<IEnumerable<Customer>> GetAllAsync()
        {
            return await _context.Customer
                .Include(c => c.User)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<ordersummaryDto>> GetOrderSummariesAsync(int customerId)
        {
            var rows = await _context.Order
                .AsNoTracking()
                .Where(o => o.Customer_id == customerId)
                .OrderByDescending(o => o.order_id)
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

        public async Task<Customer?> GetByEmailAsync(string email)
        {
            return await _context.Customer
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.User != null && c.User.Email == email);
        }

        public async Task<Customer?> GetByIdAsync(int customerId)
        {
            return await _context.Customer
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Customer_id == customerId);
        }

        public async Task<Customer?> GetByUserIdAsync(string userId)
        {
            return await _context.Customer
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.UserId == userId);
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Update(Customer customer)
        {
            _context.Customer.Update(customer);
        }

        public Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return _context.Database.BeginTransactionAsync();
        }
    }
}
