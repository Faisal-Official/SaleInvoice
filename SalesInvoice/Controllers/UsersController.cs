using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInvoice.Data;
using SalesInvoice.DTOs;
using SalesInvoice.Models;

namespace SalesInvoice.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll()
        {
            var users = await _context.Users
                .OrderBy(x => x.FullName)
                .Select(x => new UserResponse
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Username = x.Username,
                    IsActive = x.IsActive,
                    CreatedAt = x.CreatedAt,
                    PlainPassword = x.PlainPassword
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserResponse>> GetById(int id)
        {
            var user = await _context.Users.FindAsync(id);
            return user == null ? NotFound() : Ok(Map(user));
        }

        [HttpPost]
        public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request)
        {
            request.FullName = request.FullName.Trim();
            request.Username = request.Username.Trim();

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest(new { message = "Full name is required." });
            if (request.Username.Length < 3)
                return BadRequest(new { message = "Username must be at least 3 characters." });
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
                return BadRequest(new { message = "Password must be at least 6 characters." });

            if (await _context.Users.AnyAsync(x => x.Username.ToLower() == request.Username.ToLower()))
                return Conflict(new { message = $"Username '{request.Username}' already exists." });

            var user = new User
            {
                FullName = request.FullName,
                Username = request.Username,
                PasswordHash = _passwordHasher.HashPassword(null!, request.Password),
                PlainPassword = request.Password,
                IsActive = request.IsActive,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return Ok(Map(user));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<UserResponse>> Update(int id, UpdateUserRequest request)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            request.FullName = request.FullName.Trim();
            request.Username = request.Username.Trim();

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest(new { message = "Full name is required." });
            if (request.Username.Length < 3)
                return BadRequest(new { message = "Username must be at least 3 characters." });

            if (await _context.Users.AnyAsync(x => x.Id != id && x.Username.ToLower() == request.Username.ToLower()))
                return Conflict(new { message = $"Username '{request.Username}' already exists." });

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                if (request.Password.Length < 6)
                    return BadRequest(new { message = "Password must be at least 6 characters." });
                user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
                user.PlainPassword = request.Password;
            }

            user.FullName = request.FullName;
            user.Username = request.Username;
            user.IsActive = request.IsActive;
            await _context.SaveChangesAsync();

            return Ok(Map(user));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            var isUsedByInvoice = await _context.Invoices
                .AsNoTracking()
                .AnyAsync(x => x.CreatedByUserId == id);

            var isUsedByStock = await _context.StockIns
                .AsNoTracking()
                .AnyAsync(x => x.CreatedByUserId == id);

            if (isUsedByInvoice || isUsedByStock)
                return Conflict(new
                {
                    message = "This user cannot be deleted because it is used in existing invoices or stock records."
                });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static UserResponse Map(User user)
        {
            return new UserResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                PlainPassword = user.PlainPassword,
            };
        }
    }
}
