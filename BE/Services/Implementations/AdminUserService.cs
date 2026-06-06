using BusinessObjects.Common;
using BusinessObjects.Enums;
using BusinessObjects.Models;
using DataAccessObjects;
using Microsoft.EntityFrameworkCore;
using Services.Interfaces;
using System.Security.Cryptography;

namespace Services.Implementations
{
    public class AdminUserService : IAdminUserService
    {
        private readonly AppDbContext _context;

        public AdminUserService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<List<User>>> GetUsersAsync(UserRole? role)
        {
            var query = _context.Users.AsNoTracking().AsQueryable();

            if (role.HasValue)
                query = query.Where(u => u.Role == role.Value);

            var users = await query
                .OrderBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            return ServiceResult<List<User>>.Ok(users);
        }

        public async Task<ServiceResult<User>> GetUserAsync(int userId)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId);
            return user == null
                ? ServiceResult<User>.Fail("User not found.")
                : ServiceResult<User>.Ok(user);
        }

        public async Task<ServiceResult<bool>> CreateUserAsync(string fullName, string email, string? phone, string password, UserRole role, bool isActive)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            var normalizedPhone = phone?.Trim();

            if (await _context.Users.AnyAsync(u => u.Email == normalizedEmail))
                return ServiceResult<bool>.Fail("Email already exists.");

            if (!string.IsNullOrWhiteSpace(normalizedPhone) && await _context.Users.AnyAsync(u => u.Phone == normalizedPhone))
                return ServiceResult<bool>.Fail("Phone already exists.");

            _context.Users.Add(new User
            {
                FullName = fullName.Trim(),
                Email = normalizedEmail,
                Phone = normalizedPhone,
                Password = HashPassword(password),
                Role = role,
                IsActive = isActive,
                IsEmailVerified = true,
                EmailVerifiedAt = DateTime.UtcNow,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "User created.");
        }

        public async Task<ServiceResult<bool>> UpdateUserAsync(int userId, int currentUserId, string fullName, string email, string? phone, UserRole role, bool isActive)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return ServiceResult<bool>.Fail("User not found.");

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var normalizedPhone = phone?.Trim();

            if (await _context.Users.AnyAsync(u => u.UserId != user.UserId && u.Email == normalizedEmail))
                return ServiceResult<bool>.Fail("Email already exists.");

            if (!string.IsNullOrWhiteSpace(normalizedPhone) && await _context.Users.AnyAsync(u => u.UserId != user.UserId && u.Phone == normalizedPhone))
                return ServiceResult<bool>.Fail("Phone already exists.");

            if (user.UserId == currentUserId && (!isActive || role != UserRole.Admin))
                return ServiceResult<bool>.Fail("You cannot remove your own active admin access.");

            var roleChanged = user.Role != role;
            var activeChanged = user.IsActive != isActive;

            user.FullName = fullName.Trim();
            user.Email = normalizedEmail;
            user.Phone = normalizedPhone;
            user.Role = role;
            user.IsActive = isActive;

            if (roleChanged || activeChanged)
                user.SecurityStamp = Guid.NewGuid().ToString("N");

            await _context.SaveChangesAsync();
            return ServiceResult<bool>.Ok(true, "User updated.");
        }

        public async Task<ServiceResult<User>> ToggleActiveAsync(int userId, int currentUserId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return ServiceResult<User>.Fail("User not found.");

            if (user.UserId == currentUserId)
                return ServiceResult<User>.Fail("You cannot lock your own account.");

            user.IsActive = !user.IsActive;
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            await _context.SaveChangesAsync();

            return ServiceResult<User>.Ok(user, user.IsActive ? "User unlocked." : "User locked.");
        }

        public async Task<ServiceResult<bool>> ResetPasswordAsync(int userId, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return ServiceResult<bool>.Fail("User not found.");

            user.Password = HashPassword(newPassword);
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Password reset. Existing login sessions were revoked.");
        }

        public async Task<ServiceResult<bool>> RevokeStaffAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return ServiceResult<bool>.Fail("User not found.");

            if (user.Role == UserRole.Admin)
                return ServiceResult<bool>.Fail("Admin role cannot be revoked with this action.");

            user.Role = UserRole.Customer;
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            await _context.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Staff access revoked.");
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
    }
}
