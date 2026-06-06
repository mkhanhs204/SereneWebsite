using BusinessObjects.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using System.Net;
using System.Net.Mail;

namespace Services.Implementations
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_configuration["Email:Smtp:Host"]) &&
            !string.IsNullOrWhiteSpace(_configuration["Email:SenderAddress"]);

        public Task<ServiceResult<bool>> SendEmailVerificationAsync(string toEmail, string recipientName, string verificationUrl)
        {
            var subject = "Verify your Serene account";
            var body = BuildTemplate(
                "Verify your email",
                recipientName,
                "Thanks for creating a Serene account. Please verify your email before signing in.",
                "Verify email",
                verificationUrl);

            return SendAsync(toEmail, subject, body);
        }

        public Task<ServiceResult<bool>> SendPasswordResetAsync(string toEmail, string recipientName, string resetUrl)
        {
            var subject = "Reset your Serene password";
            var body = BuildTemplate(
                "Reset your password",
                recipientName,
                "We received a request to reset your password. This link expires soon, so please use it as soon as possible.",
                "Reset password",
                resetUrl);

            return SendAsync(toEmail, subject, body);
        }

        private async Task<ServiceResult<bool>> SendAsync(string toEmail, string subject, string htmlBody)
        {
            if (!IsConfigured)
            {
                _logger.LogWarning("SMTP email is not configured. Email to {ToEmail} with subject {Subject} was not sent.", toEmail, subject);
                return ServiceResult<bool>.Fail("Email service is not configured.");
            }

            try
            {
                var host = _configuration["Email:Smtp:Host"]!;
                var port = GetConfigInt("Email:Smtp:Port", 587);
                var userName = _configuration["Email:Smtp:UserName"];
                var password = _configuration["Email:Smtp:Password"];
                var enableSsl = GetConfigBool("Email:Smtp:EnableSsl", true);
                var senderAddress = _configuration["Email:SenderAddress"]!;
                var senderName = _configuration["Email:SenderName"] ?? "Serene";

                using var message = new MailMessage
                {
                    From = new MailAddress(senderAddress, senderName),
                    Subject = subject,
                    Body = htmlBody,
                    IsBodyHtml = true
                };
                message.To.Add(new MailAddress(toEmail));

                using var smtpClient = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl
                };

                if (!string.IsNullOrWhiteSpace(userName))
                    smtpClient.Credentials = new NetworkCredential(userName, password);

                await smtpClient.SendMailAsync(message);

                _logger.LogInformation("Email with subject {Subject} sent to {ToEmail}.", subject, toEmail);
                return ServiceResult<bool>.Ok(true, "Email sent.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email with subject {Subject} to {ToEmail}.", subject, toEmail);
                return ServiceResult<bool>.Fail("Email could not be sent.");
            }
        }

        private static string BuildTemplate(string title, string recipientName, string message, string buttonText, string url)
        {
            var safeName = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(recipientName) ? "there" : recipientName);
            var safeTitle = WebUtility.HtmlEncode(title);
            var safeMessage = WebUtility.HtmlEncode(message);
            var safeButtonText = WebUtility.HtmlEncode(buttonText);
            var safeUrl = WebUtility.HtmlEncode(url);

            return $"""
                <!doctype html>
                <html>
                <body style="font-family:Arial,sans-serif;background:#f7f7f4;color:#20211f;padding:24px">
                    <div style="max-width:560px;margin:0 auto;background:#fff;border:1px solid #dcddd6;border-radius:8px;padding:28px">
                        <h1 style="margin:0 0 12px">{safeTitle}</h1>
                        <p>Hello {safeName},</p>
                        <p>{safeMessage}</p>
                        <p style="margin:28px 0">
                            <a href="{safeUrl}" style="background:#2f6f61;color:#fff;padding:12px 18px;border-radius:6px;text-decoration:none">{safeButtonText}</a>
                        </p>
                        <p style="color:#6b6d66;font-size:13px">If the button does not work, open this link:</p>
                        <p style="word-break:break-all;font-size:13px"><a href="{safeUrl}">{safeUrl}</a></p>
                    </div>
                </body>
                </html>
                """;
        }

        private int GetConfigInt(string key, int fallback)
        {
            return int.TryParse(_configuration[key], out var value) ? value : fallback;
        }

        private bool GetConfigBool(string key, bool fallback)
        {
            return bool.TryParse(_configuration[key], out var value) ? value : fallback;
        }
    }
}
