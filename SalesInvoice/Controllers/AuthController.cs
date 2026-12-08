using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SalesInvoice.Data;
using SalesInvoice.DTOs;
using SalesInvoice.Models;

namespace SalesInvoice.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public AuthController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest(new { message = "Full name is required." });

            request.Username = request.Username.Trim();
            if (request.Username.Length < 3)
                return BadRequest(new { message = "Username must be at least 3 characters." });

            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
                return BadRequest(new { message = "Password must be at least 6 characters." });

            if (await _context.Users.AnyAsync(x => x.Username == request.Username))
                return Conflict(new { message = "Username already exists." });

            var user = new User
            {
                FullName = request.FullName.Trim(),
                Username = request.Username,
                PasswordHash = _passwordHasher.HashPassword(null!, request.Password),
                PlainPassword = request.Password,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return await CreateAuthResponse(user);
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
        {
            var username = request.Username.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Username == username);

            if (user == null || !user.IsActive)
                return Unauthorized(new { message = "Invalid username or password." });

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (verification == PasswordVerificationResult.Failed)
            {
                // Support the existing seeded plain-text admin password during upgrade.
                if (user.PasswordHash == request.Password)
                {
                    user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
                    user.PlainPassword = request.Password;
                    await _context.SaveChangesAsync();
                }
                else
                {
                    return Unauthorized(new { message = "Invalid username or password." });
                }
            }
            else if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
                user.PlainPassword = request.Password;
                await _context.SaveChangesAsync();
            }

            return await CreateAuthResponse(user);
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<AuthResponse>> Me()
        {
            var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idValue, out var userId))
                return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsActive)
                return Unauthorized();

            return await CreateAuthResponse(user);
        }

        private Task<AuthResponse> CreateAuthResponse(User user)
        {
            var jwtSection = _configuration.GetSection("Jwt");
            var key = jwtSection["Key"] ?? throw new InvalidOperationException("JWT Key is not configured.");
            var issuer = jwtSection["Issuer"];
            var audience = jwtSection["Audience"];
            var expirationMinutes = int.TryParse(jwtSection["ExpirationMinutes"], out var minutes) ? minutes : 480;
            var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiresAt,
                signingCredentials: credentials);

            var response = new AuthResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAt = expiresAt
            };

            return Task.FromResult(response);
        }
    }
}
