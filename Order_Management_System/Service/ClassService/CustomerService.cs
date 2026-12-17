using Microsoft.AspNetCore.Identity;
using Order_Management_System.Assist.interfaces_service;
using Order_Management_System.DTO;
using Order_Management_System.DTOs;
using Order_Management_System.DTOs.Customer;
using Order_Management_System.Entity;
using Order_Management_System.Exceptions;
using Order_Management_System.Security;

namespace Order_Management_System.Assist.Classes_service
{
    public class CustomerService : ICustomerService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly UserManager<Application_user> _userManager;

        public CustomerService(ICustomerRepository customerRepository, UserManager<Application_user> userManager)
        {
            _customerRepository = customerRepository;
            _userManager = userManager;
        }

        public Task<Customer?> GetByIdAsync(int customerId) => _customerRepository.GetByIdAsync(customerId);

        public Task<Customer?> GetByUserIdAsync(string userId) => _customerRepository.GetByUserIdAsync(userId);

        public Task<Customer?> GetByEmailAsync(string email) => _customerRepository.GetByEmailAsync(email);

        public Task<IEnumerable<Customer>> GetAllAsync() => _customerRepository.GetAllAsync();

        public Task<CustomerResponseDto> CreateCustomerAsync(CreateCustomerRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            return CreateUserWithProfileAsync(
                request.Name, request.Email, request.Password, request.PhoneNumber, request.Address, request.City);
        }

        public Task<CustomerResponseDto> RegisterAsync(RegisterDTO request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.Password != request.ConfirmPassword)
                throw new BadRequestException("Password and ConfirmPassword do not match.");

            return CreateUserWithProfileAsync(
                request.UserName, request.Email, request.Password, request.PhoneNumber, request.Address, request.City);
        }

        public async Task<Application_user> RegisterExternalAsync(string email, string displayName, string provider, string providerKey)
        {
            var user = new Application_user
            {
                UserName = $"{provider.ToLowerInvariant()}_{providerKey}",
                Email = email,
                EmailConfirmed = true
            };

            await using var transaction = await _customerRepository.BeginTransactionAsync();

            var created = await _userManager.CreateAsync(user);
            if (!created.Succeeded)
                throw ToException(created, "Registration");

            var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Customer);
            if (!roleResult.Succeeded)
                throw new InvalidOperationException("Could not assign the Customer role: " + Describe(roleResult));

            var loginResult = await _userManager.AddLoginAsync(user, new UserLoginInfo(provider, providerKey, provider));
            if (!loginResult.Succeeded)
                throw ToException(loginResult, "Linking the external login");

            await _customerRepository.AddAsync(NewProfile(user.Id, displayName, null, null, null));
            await _customerRepository.SaveChangesAsync();

            await transaction.CommitAsync();
            return user;
        }

        public async Task EnsureCustomerProfileAsync(Application_user user, string displayName)
        {
            if (!await _userManager.IsInRoleAsync(user, RoleNames.Customer))
                return;

            if (await _customerRepository.GetByUserIdAsync(user.Id) != null)
                return;

            await _customerRepository.AddAsync(NewProfile(user.Id, displayName, null, null, null));
            await _customerRepository.SaveChangesAsync();
        }

        public async Task<bool> UpdateCustomerAsync(
            int customerId, string name, string phoneNumber, string address, string? city, bool isActive)
        {
            var customer = await _customerRepository.GetByIdAsync(customerId);
            if (customer == null)
                return false;

            customer.Name = name;
            customer.PhoneNumber = phoneNumber;
            customer.Address = address;
            customer.City = city;
            customer.IsActive = isActive;

            _customerRepository.Update(customer);
            await _customerRepository.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteCustomerAsync(int customerId)
        {
            var customer = await _customerRepository.GetByIdAsync(customerId);
            if (customer == null)
                return false;

            _customerRepository.Delete(customer);
            await _customerRepository.SaveChangesAsync();
            return true;
        }

        public async Task<List<ordersummaryDto>> GetOrdersAsync(int customerId, string userId, bool isAdmin)
        {
            var customer = await _customerRepository.GetByIdAsync(customerId);

            if (!isAdmin && (customer == null || customer.UserId != userId))
                throw new ForbiddenException("You are not allowed to access this customer's orders.");

            if (customer == null)
                throw new NotFoundException($"Customer {customerId} was not found.");

            return await _customerRepository.GetOrderSummariesAsync(customerId);
        }

        private async Task<CustomerResponseDto> CreateUserWithProfileAsync(
            string name, string email, string password, string? phone, string? address, string? city)
        {
            email = email.Trim();

            if (await _userManager.FindByEmailAsync(email) != null)
                throw new ConflictException("Email is already registered.");

            var user = new Application_user
            {
                UserName = email,
                Email = email,
                PhoneNumber = phone
            };

            // The Identity stores and the repositories share one DbContext, so a single
            // transaction covers user, role and customer profile: all or nothing.
            await using var transaction = await _customerRepository.BeginTransactionAsync();

            var created = await _userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                throw ToException(created, "Registration");

            var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Customer);
            if (!roleResult.Succeeded)
                throw new InvalidOperationException("Could not assign the Customer role: " + Describe(roleResult));

            var customer = NewProfile(user.Id, name, phone, address, city);
            await _customerRepository.AddAsync(customer);
            await _customerRepository.SaveChangesAsync();

            await transaction.CommitAsync();

            return new CustomerResponseDto
            {
                CustomerId = customer.Customer_id,
                UserId = customer.UserId,
                Name = customer.Name,
                Email = user.Email,
                PhoneNumber = customer.PhoneNumber,
                Address = customer.Address,
                City = customer.City,
                CreatedAt = customer.CreatedAt,
                IsActive = customer.IsActive
            };
        }

        private static Customer NewProfile(string userId, string name, string? phone, string? address, string? city) => new()
        {
            Name = name.Trim(),
            PhoneNumber = phone ?? string.Empty,
            Address = address ?? string.Empty,
            City = city,
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        private static string Describe(IdentityResult result) =>
            string.Join(" | ", result.Errors.Select(e => e.Description));

        private static AppException ToException(IdentityResult result, string action)
        {
            if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                return new ConflictException("Email is already registered.");

            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            return new BadRequestException($"{action} failed.", errors);
        }
    }
}
