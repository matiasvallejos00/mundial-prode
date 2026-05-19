using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MundialProde.Data;
using MundialProde.Models;

namespace MundialProde.Services
{
    public interface IAuthService
    {
        Task<(bool Success, string Token, string Error)> RegisterAsync(string username, string email, string password);
        Task<(bool Success, string Token, string Error)> LoginAsync(string email, string password);
        Task<User?> GetUserByIdAsync(int userId);
        Task UpdateNotificationPreferenceAsync(int userId, bool emailNotif, bool emailSummary);
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailSvc;

        public AuthService(AppDbContext db, IConfiguration config, IEmailService emailSvc)
        { _db = db; _config = config; _emailSvc = emailSvc; }

        public async Task<(bool Success, string Token, string Error)> RegisterAsync(
            string username, string email, string password)
        {
            if (await _db.Users.AnyAsync(u => u.Email == email))
                return (false, "", "El email ya está registrado");
            if (await _db.Users.AnyAsync(u => u.Username == username))
                return (false, "", "El nombre de usuario ya existe");

            var superEmails = _config.GetSection("SuperUsers").Get<string[]>() ?? Array.Empty<string>();
            var user = new User
            {
                Username = username, Email = email,
                PasswordHash = HashPassword(password),
                AvatarUrl = $"https://api.dicebear.com/7.x/avataaars/svg?seed={username}",
                IsSuperUser = superEmails.Contains(email)
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            _ = Task.Run(() => _emailSvc.SendWelcomeAsync(email, username));
            return (true, GenerateToken(user), "");
        }

        public async Task<(bool Success, string Token, string Error)> LoginAsync(string email, string password)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || !VerifyPassword(password, user.PasswordHash))
                return (false, "", "Email o contraseña incorrectos");
            user.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return (true, GenerateToken(user), "");
        }

        public async Task<User?> GetUserByIdAsync(int userId) => await _db.Users.FindAsync(userId);

        public async Task UpdateNotificationPreferenceAsync(int userId, bool emailNotif, bool emailSummary)
        {
            var u = await _db.Users.FindAsync(userId);
            if (u != null) { u.EmailNotifications = emailNotif; u.EmailMatchDaySummary = emailSummary; await _db.SaveChangesAsync(); }
        }

        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(password + "MundialSalt2026")));
        }
        private bool VerifyPassword(string p, string h) => HashPassword(p) == h;

        private string GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                _config["Jwt:Key"] ?? "MundialProdeSecretKey2026SuperLargo!"));
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("superuser", user.IsSuperUser.ToString())
            };
            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"] ?? "MundialProde",
                audience: _config["Jwt:Audience"] ?? "MundialProdeUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddDays(30),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
