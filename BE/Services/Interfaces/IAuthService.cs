using BusinessObjects.Models;
using BusinessObjects.Common;
using Services.Models;

namespace Services.Interfaces
{
    public interface IAuthService
    {
        Task<ServiceResult<User>> LoginAsync(string email, string password);
        Task<ServiceResult<User>> LoginWithGoogleAsync(string googleId, string email, string fullName, string? avatarUrl);
        Task<ServiceResult<User>> RegisterAsync(User user, string password, string confirmPassword, string province, string district, string ward, string address);
        Task<ServiceResult<bool>> LogoutAsync(int userId);
        Task<ServiceResult<bool>> VerifyEmailAsync(string token);
        Task<ServiceResult<string>> ResendVerificationEmailAsync(string email);
        Task<ServiceResult<string>> ForgotPasswordAsync(string email);
        Task<ServiceResult<bool>> ResetPasswordAsync(string token, string newPassword, string confirmPassword);
        Task<ServiceResult<User>> GetProfileAsync(int userId);
        Task<ServiceResult<bool>> UpdateProfileFitAsync(int userId, ProfileFitUpdateModel model);
    }
}
