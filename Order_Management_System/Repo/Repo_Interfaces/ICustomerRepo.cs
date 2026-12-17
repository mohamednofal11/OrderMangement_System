using Microsoft.EntityFrameworkCore.Storage;
using Order_Management_System.DTO;
using Order_Management_System.Entity;

namespace Order_Management_System.Assist.interfaces_service
{
    public interface ICustomerRepository
    {
        Task<Customer?> GetByIdAsync(int customerId);
        Task<Customer?> GetByUserIdAsync(string userId);
        Task<Customer?> GetByEmailAsync(string email);
        Task<IEnumerable<Customer>> GetAllAsync();
        Task<bool> EmailExistsAsync(string email);

        Task AddAsync(Customer customer);
        void Update(Customer customer);
        void Delete(Customer customer);

        /// <summary>Order summaries of one customer (newest first).</summary>
        Task<List<ordersummaryDto>> GetOrderSummariesAsync(int customerId);

        Task<int> SaveChangesAsync();

        /// <summary>Starts a database transaction shared with the Identity stores (same DbContext).</summary>
        Task<IDbContextTransaction> BeginTransactionAsync();
    }
}
