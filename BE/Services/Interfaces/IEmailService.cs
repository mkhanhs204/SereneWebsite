using BusinessObjects.Common;

namespace Services.Interfaces
{
    public interface IEmailService
    {
        bool IsConfigured { get; }

        Task<ServiceResult<bool>> SendEmailVerificationAsync(string toEmail, string recipientName, string verificationUrl);

        Task<ServiceResult<bool>> SendPasswordResetAsync(string toEmail, string recipientName, string resetUrl);
    }
}
