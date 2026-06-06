using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Services.Interfaces;
using Services.Models;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;

        public AuthService(AppDbContext context, IConfiguration configuration, ILogger<AuthService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<ServiceResult<User>> LoginAsync(string email, string password)
        {
            var normalizedEmail = NormalizeEmail(email);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null)
            {
                _logger.LogWarning("Login failed for unknown email {Email}.", normalizedEmail);
                return ServiceResult<User>.Fail("Email or password is incorrect.");
            }

            if (!VerifyPassword(password, user.Password))
            {
                _logger.LogWarning("Login failed because password is invalid for user {UserId}.", user.UserId);
                return ServiceResult<User>.Fail("Email or password is incorrect.");
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("Login blocked because user {UserId} is inactive.", user.UserId);
                return ServiceResult<User>.Fail("Your account has been locked.");
            }

            if (!user.IsEmailVerified)
            {
                _logger.LogWarning("Login blocked because user {UserId} email is not verified.", user.UserId);
                return ServiceResult<User>.Fail("Email has not been verified.");
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} logged in with role {Role}.", user.UserId, user.Role);
            return ServiceResult<User>.Ok(user, "Login successful.");
        }

        public async Task<ServiceResult<User>> LoginWithGoogleAsync(string googleId, string email, string fullName, string? avatarUrl)
        {
            if (string.IsNullOrWhiteSpace(googleId))
                return ServiceResult<User>.Fail("Google account identifier is missing.");

            var normalizedEmail = NormalizeEmail(email);
            if (!IsValidEmail(normalizedEmail))
                return ServiceResult<User>.Fail("Google account email is invalid.");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.GoogleId == googleId);
            var now = DateTime.UtcNow;

            if (user == null)
            {
                user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

                if (user != null)
                {
                    if (!user.IsActive)
                    {
                        _logger.LogWarning("Google login blocked because user {UserId} is inactive.", user.UserId);
                        return ServiceResult<User>.Fail("Your account has been locked.");
                    }

                    if (user.Role != UserRole.Customer)
                    {
                        _logger.LogWarning("Google auto-link blocked for internal user {UserId}.", user.UserId);
                        return ServiceResult<User>.Fail("This email belongs to an internal account. Please use password login.");
                    }

                    user.GoogleId = googleId;
                    user.IsEmailVerified = true;
                    user.EmailVerifiedAt ??= now;
                    user.AvatarUrl = string.IsNullOrWhiteSpace(user.AvatarUrl) ? avatarUrl : user.AvatarUrl;
                    user.SecurityStamp = Guid.NewGuid().ToString("N");
                }
                else
                {
                    user = new User
                    {
                        Email = normalizedEmail,
                        FullName = string.IsNullOrWhiteSpace(fullName) ? normalizedEmail : fullName.Trim(),
                        Password = HashPassword(GenerateToken()),
                        Role = UserRole.Customer,
                        IsActive = true,
                        GoogleId = googleId,
                        AvatarUrl = avatarUrl,
                        IsEmailVerified = true,
                        EmailVerifiedAt = now,
                        SecurityStamp = Guid.NewGuid().ToString("N"),
                        CreatedAt = now
                    };

                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    _context.Carts.Add(new Cart
                    {
                        UserId = user.UserId,
                        CreatedAt = now
                    });
                }
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("Google login blocked because user {UserId} is inactive.", user.UserId);
                return ServiceResult<User>.Fail("Your account has been locked.");
            }

            user.LastLoginAt = now;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} logged in with Google.", user.UserId);
            return ServiceResult<User>.Ok(user, "Google login successful.");
        }

        public async Task<ServiceResult<User>> RegisterAsync(
            User user,
            string password,
            string confirmPassword,
            string province,
            string district,
            string ward,
            string address)
        {
            if (password != confirmPassword)
                return ServiceResult<User>.Fail("Password confirmation does not match.");

            var passwordError = ValidatePasswordStrength(password);
            if (passwordError != null)
                return ServiceResult<User>.Fail(passwordError);

            var normalizedEmail = NormalizeEmail(user.Email);
            if (!IsValidEmail(normalizedEmail))
                return ServiceResult<User>.Fail("Invalid email.");

            if (await _context.Users.AnyAsync(u => u.Email == normalizedEmail))
                return ServiceResult<User>.Fail("This email is already registered.");

            if (!string.IsNullOrWhiteSpace(user.Phone) && await _context.Users.AnyAsync(u => u.Phone == user.Phone))
                return ServiceResult<User>.Fail("This phone number is already registered.");

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var dbTransaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    user.Email = normalizedEmail;
                    user.Password = HashPassword(password);
                    user.Role = UserRole.Customer;
                    user.IsActive = true;
                    user.IsEmailVerified = false;
                    user.EmailVerifiedAt = null;
                    user.SecurityStamp = Guid.NewGuid().ToString("N");
                    user.CreatedAt = DateTime.UtcNow;

                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    var verificationToken = GenerateToken();
                    _context.EmailVerificationTokens.Add(new EmailVerificationToken
                    {
                        UserId = user.UserId,
                        TokenHash = HashToken(verificationToken),
                        ExpiresAt = DateTime.UtcNow.AddHours(GetConfigInt("Auth:EmailVerificationExpirationHours", 24)),
                        CreatedAt = DateTime.UtcNow
                    });

                    _context.Addresses.Add(new Address
                    {
                        UserId = user.UserId,
                        ReceiverName = user.FullName,
                        Phone = user.Phone ?? string.Empty,
                        Province = province.Trim(),
                        District = district.Trim(),
                        Ward = ward.Trim(),
                        DetailAddress = address.Trim(),
                        IsDefault = true,
                        CreatedAt = DateTime.UtcNow
                    });

                    _context.Carts.Add(new Cart
                    {
                        UserId = user.UserId,
                        CreatedAt = DateTime.UtcNow
                    });

                    await _context.SaveChangesAsync();
                    await dbTransaction.CommitAsync();

                    _logger.LogInformation("User {UserId} registered with email verification pending.", user.UserId);
                    return ServiceResult<User>.Ok(user, verificationToken);
                }
                catch (DbUpdateException ex)
                {
                    await dbTransaction.RollbackAsync();
                    _logger.LogWarning(ex, "Registration failed because email or phone already exists. Email: {Email}.", normalizedEmail);
                    return ServiceResult<User>.Fail("Email or phone number already exists.");
                }
                catch (Exception ex)
                {
                    await dbTransaction.RollbackAsync();
                    _logger.LogError(ex, "Registration failed unexpectedly for email {Email}.", normalizedEmail);
                    return ServiceResult<User>.Fail("Register failed. Please try again later.");
                }
            });
        }

        public Task<ServiceResult<bool>> LogoutAsync(int userId)
        {
            return Task.FromResult(ServiceResult<bool>.Ok(true, "Logout successful."));
        }

        public async Task<ServiceResult<bool>> VerifyEmailAsync(string token)
        {
            var tokenHash = HashToken(token);
            var verificationToken = await _context.EmailVerificationTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t =>
                    t.TokenHash == tokenHash &&
                    t.UsedAt == null &&
                    t.ExpiresAt > DateTime.UtcNow);

            if (verificationToken == null)
                return ServiceResult<bool>.Fail("Verification link is invalid or expired.");

            verificationToken.UsedAt = DateTime.UtcNow;
            verificationToken.User.IsEmailVerified = true;
            verificationToken.User.EmailVerifiedAt = DateTime.UtcNow;
            verificationToken.User.SecurityStamp = Guid.NewGuid().ToString("N");

            await _context.SaveChangesAsync();

            _logger.LogInformation("Email verified for user {UserId}.", verificationToken.UserId);
            return ServiceResult<bool>.Ok(true, "Email verified successfully.");
        }

        public async Task<ServiceResult<string>> ResendVerificationEmailAsync(string email)
        {
            var normalizedEmail = NormalizeEmail(email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
            const string genericMessage = "If the email exists and still needs verification, verification instructions were sent.";

            if (user == null || !user.IsActive)
            {
                _logger.LogInformation("Verification email requested for non-existing or inactive email {Email}.", normalizedEmail);
                return ServiceResult<string>.Ok(string.Empty, genericMessage);
            }

            if (user.IsEmailVerified)
                return ServiceResult<string>.Ok(string.Empty, genericMessage);

            var throttleCutoff = DateTime.UtcNow.AddMinutes(-2);
            var recentTokenExists = await _context.EmailVerificationTokens
                .AnyAsync(t => t.UserId == user.UserId && t.UsedAt == null && t.CreatedAt >= throttleCutoff);

            if (recentTokenExists)
                return ServiceResult<string>.Fail("Please wait a few minutes before requesting another verification email.");

            var activeTokens = await _context.EmailVerificationTokens
                .Where(t => t.UserId == user.UserId && t.UsedAt == null)
                .ToListAsync();

            foreach (var activeToken in activeTokens)
                activeToken.UsedAt = DateTime.UtcNow;

            var verificationToken = GenerateToken();
            _context.EmailVerificationTokens.Add(new EmailVerificationToken
            {
                UserId = user.UserId,
                TokenHash = HashToken(verificationToken),
                ExpiresAt = DateTime.UtcNow.AddHours(GetConfigInt("Auth:EmailVerificationExpirationHours", 24)),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            _logger.LogInformation("Verification email token recreated for user {UserId}.", user.UserId);
            return ServiceResult<string>.Ok(verificationToken, genericMessage);
        }

        public async Task<ServiceResult<string>> ForgotPasswordAsync(string email)
        {
            var normalizedEmail = NormalizeEmail(email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);

            if (user == null || !user.IsActive)
            {
                _logger.LogInformation("Password reset requested for non-existing or inactive email {Email}.", normalizedEmail);
                return ServiceResult<string>.Ok(string.Empty, "If the email exists, password reset instructions were sent.");
            }

            var token = GenerateToken();
            _context.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.UserId,
                TokenHash = HashToken(token),
                ExpiresAt = DateTime.UtcNow.AddHours(GetConfigInt("Auth:PasswordResetExpirationHours", 1)),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            _logger.LogInformation("Password reset token created for user {UserId}.", user.UserId);
            return ServiceResult<string>.Ok(token, "If the email exists, password reset instructions were sent.");
        }

        public async Task<ServiceResult<bool>> ResetPasswordAsync(string token, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
                return ServiceResult<bool>.Fail("Password confirmation does not match.");

            var passwordError = ValidatePasswordStrength(newPassword);
            if (passwordError != null)
                return ServiceResult<bool>.Fail(passwordError);

            var tokenHash = HashToken(token);
            var resetToken = await _context.PasswordResetTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t =>
                    t.TokenHash == tokenHash &&
                    t.UsedAt == null &&
                    t.ExpiresAt > DateTime.UtcNow);

            if (resetToken == null)
            {
                _logger.LogWarning("Password reset failed because token is invalid or expired.");
                return ServiceResult<bool>.Fail("Password reset link is invalid or expired.");
            }

            resetToken.UsedAt = DateTime.UtcNow;
            resetToken.User.Password = HashPassword(newPassword);
            resetToken.User.SecurityStamp = Guid.NewGuid().ToString("N");

            var otherActiveTokens = await _context.PasswordResetTokens
                .Where(t => t.UserId == resetToken.UserId && t.PasswordResetTokenId != resetToken.PasswordResetTokenId && t.UsedAt == null)
                .ToListAsync();

            foreach (var activeToken in otherActiveTokens)
                activeToken.UsedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Password reset successfully for user {UserId}.", resetToken.UserId);
            return ServiceResult<bool>.Ok(true, "Password reset successfully.");
        }

        public async Task<ServiceResult<User>> GetProfileAsync(int userId)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.Addresses)
                .Include(u => u.BodyMeasurement)
                .Include(u => u.FitPreference)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return ServiceResult<User>.Fail("User not found.");

            return ServiceResult<User>.Ok(user);
        }

        public async Task<ServiceResult<bool>> UpdateProfileFitAsync(int userId, ProfileFitUpdateModel model)
        {
            var user = await _context.Users
                .Include(u => u.BodyMeasurement)
                .Include(u => u.FitPreference)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
                return ServiceResult<bool>.Fail("User not found.");

            if (!model.Chest.HasValue || !model.Waist.HasValue || !model.Hip.HasValue)
                return ServiceResult<bool>.Fail("Chest, waist, and hip are required for size recommendations.");

            var measurement = user.BodyMeasurement ?? new UserBodyMeasurement
            {
                UserId = userId
            };

            measurement.Height = model.Height;
            measurement.Weight = model.Weight;
            measurement.Chest = model.Chest;
            measurement.Waist = model.Waist;
            measurement.Hip = model.Hip;
            measurement.Gender = model.Gender;
            measurement.UpdatedAt = DateTime.UtcNow;

            if (user.BodyMeasurement == null)
                _context.UserBodyMeasurements.Add(measurement);

            var preference = user.FitPreference ?? new UserFitPreference
            {
                UserId = userId
            };

            preference.PreferredFit = model.PreferredFit;
            preference.LikesOversize = model.LikesOversize;
            preference.AvoidTightChest = model.AvoidTightChest;
            preference.AvoidTightWaist = model.AvoidTightWaist;
            preference.AvoidTightHip = model.AvoidTightHip;
            preference.SensitiveSkin = model.SensitiveSkin;
            preference.PreferredMaterials = model.PreferredMaterials?.Trim();
            preference.DislikedMaterials = model.DislikedMaterials?.Trim();
            preference.UpdatedAt = DateTime.UtcNow;

            if (user.FitPreference == null)
                _context.UserFitPreferences.Add(preference);

            user.Gender = model.Gender;
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Body measurements updated.");
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256);
            byte[] hash = pbkdf2.GetBytes(32);
            byte[] hashBytes = new byte[48];
            Array.Copy(salt, 0, hashBytes, 0, 16);
            Array.Copy(hash, 0, hashBytes, 16, 32);
            return Convert.ToBase64String(hashBytes);
        }

        private static bool VerifyPassword(string password, string storedHash)
        {
            try
            {
                byte[] hashBytes = Convert.FromBase64String(storedHash);
                if (hashBytes.Length != 48)
                    return false;

                byte[] salt = new byte[16];
                Array.Copy(hashBytes, 0, salt, 0, 16);

                using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256);
                byte[] testHash = pbkdf2.GetBytes(32);

                return CryptographicOperations.FixedTimeEquals(hashBytes.AsSpan(16, 32), testHash.AsSpan());
            }
            catch
            {
                return false;
            }
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        private static bool IsValidEmail(string email) => Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        private static string? ValidatePasswordStrength(string password)
        {
            if (password.Length < 6)
                return "Password must contain at least 6 characters.";

            return null;
        }

        private static string GenerateToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(bytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .TrimEnd('=');
        }

        private static string HashToken(string token)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(token);
            return Convert.ToHexString(SHA256.HashData(bytes));
        }

        private int GetConfigInt(string key, int fallback)
        {
            return int.TryParse(_configuration[key], out var value) ? value : fallback;
        }
    }
}
