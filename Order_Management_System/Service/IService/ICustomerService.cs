using Order_Management_System.DTO;
using Order_Management_System.DTOs;
using Order_Management_System.DTOs.Customer;
using Order_Management_System.Entity;

namespace Order_Management_System.Assist.interfaces_service
{
    public interface ICustomerService
    {
        Task<Customer?> GetByIdAsync(int customerId);
        Task<Customer?> GetByUserIdAsync(string userId);
        Task<Customer?> GetByEmailAsync(string email);
        Task<IEnumerable<Customer>> GetAllAsync();
        Task<bool> UpdateCustomerAsync(int customerId, string name, string phoneNumber, string address, string? city, bool isActive);
        Task<bool> DeleteCustomerAsync(int customerId);

        /// <summary>Creates Identity user + Customer role + Customer profile in one transaction.</summary>
        Task<CustomerResponseDto> CreateCustomerAsync(CreateCustomerRequest request);

        /// <summary>Public registration (same workflow as CreateCustomerAsync; the role is always Customer).</summary>
        Task<CustomerResponseDto> RegisterAsync(RegisterDTO request);

        /// <summary>Creates a user for an external login (Google) with role and profile, in one transaction.</summary>
        Task<Application_user> RegisterExternalAsync(string email, string displayName, string provider, string providerKey);

        /// <summary>Creates the Customer profile for a Customer-role user that has none yet.</summary>
        Task EnsureCustomerProfileAsync(Application_user user, string displayName);

        /// <summary>Order history; only the owner or an admin may read it.</summary>
        Task<List<ordersummaryDto>> GetOrdersAsync(int customerId, string userId, bool isAdmin);
    }
}
