using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;

namespace Services.Interfaces
{
    public interface IAdminUserService
    {
        Task<ServiceResult<List<User>>> GetUsersAsync(UserRole? role);
        Task<ServiceResult<User>> GetUserAsync(int userId);
        Task<ServiceResult<bool>> CreateUserAsync(string fullName, string email, string? phone, string password, UserRole role, bool isActive);
        Task<ServiceResult<bool>> UpdateUserAsync(int userId, int currentUserId, string fullName, string email, string? phone, UserRole role, bool isActive);
        Task<ServiceResult<User>> ToggleActiveAsync(int userId, int currentUserId);
        Task<ServiceResult<bool>> ResetPasswordAsync(int userId, string newPassword);
        Task<ServiceResult<bool>> RevokeStaffAsync(int userId);
    }
}
