using BusinessObjects.Common;
using BusinessObjects.Models;
using Services.Models;

namespace Services.Interfaces
{
    public interface IManagerCustomerService
    {
        Task<ServiceResult<List<User>>> GetCustomersAsync(string? searchTerm);
        Task<ServiceResult<PagedResult<ManagerCustomerListItem>>> GetCustomersPageAsync(string? searchTerm, int pageNumber, int pageSize);
        Task<ServiceResult<User>> GetCustomerDetailsAsync(int customerId);
    }
}
