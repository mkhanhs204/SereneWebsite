using BusinessObjects.Common;
using Services.Models;

namespace Services.Interfaces
{
    public interface IManagerDashboardService
    {
        Task<ServiceResult<ManagerDashboardStats>> GetDashboardStatsAsync();
    }
}
