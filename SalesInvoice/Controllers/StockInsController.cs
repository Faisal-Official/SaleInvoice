using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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
    public class StockInsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StockInsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<ActionResult<StockInResponse>> Create(CreateStockInRequest request)
        {
            if (request.Quantity <= 0)
                return BadRequest(new { message = "Quantity must be greater than zero." });

            var userId = GetCurrentUserId();
            if (userId == null)
                return Unauthorized();

            var product = await _context.Products.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.ProductId && x.IsActive);
            if (product == null)
                return NotFound(new { message = "Product not found or inactive." });

            var brand = await _context.Brands.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.BrandId && x.IsActive);
            if (brand == null)
                return NotFound(new { message = "Brand not found or inactive." });

            var entry = new StockIn
            {
                StockInDate = request.StockInDate?.Date ?? DateTime.Now.Date,
                ProductId = product.Id,
                BrandId = brand.Id,
                Quantity = request.Quantity,
                Remarks = Clean(request.Remarks),
                CreatedByUserId = userId.Value,
                CreatedAt = DateTime.Now
            };

            _context.StockIns.Add(entry);
            await _context.SaveChangesAsync();

            var response = await BuildResponse(entry.Id);
            return response == null ? NotFound() : Ok(response);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<StockInResponse>>> GetList(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int? productId,
            [FromQuery] int? brandId)
        {
            var query = _context.StockIns
                .Include(x => x.Product)
                .Include(x => x.Brand)
                .Include(x => x.CreatedByUser)
                .AsNoTracking()
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.StockInDate >= fromDate.Value.Date);

            if (toDate.HasValue)
                query = query.Where(x => x.StockInDate < toDate.Value.Date.AddDays(1));

            if (productId.HasValue)
                query = query.Where(x => x.ProductId == productId.Value);

            if (brandId.HasValue)
                query = query.Where(x => x.BrandId == brandId.Value);

            var entries = await query
                .OrderByDescending(x => x.StockInDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            return Ok(entries.Select(MapResponse));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<StockInResponse>> GetById(int id)
        {
            var response = await BuildResponse(id);
            return response == null ? NotFound() : Ok(response);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<StockInResponse>> Update(int id, UpdateStockInRequest request)
        {
            if (request.Quantity <= 0)
                return BadRequest(new { message = "Quantity must be greater than zero." });

            var entry = await _context.StockIns.FindAsync(id);
            if (entry == null)
                return NotFound();

            if (!await _context.Products.AnyAsync(x => x.Id == request.ProductId && x.IsActive))
                return NotFound(new { message = "Product not found or inactive." });

            if (!await _context.Brands.AnyAsync(x => x.Id == request.BrandId && x.IsActive))
                return NotFound(new { message = "Brand not found or inactive." });

            entry.StockInDate = request.StockInDate == default ? DateTime.Now.Date : request.StockInDate.Date;
            entry.ProductId = request.ProductId;
            entry.BrandId = request.BrandId;
            entry.Quantity = request.Quantity;
            entry.Remarks = Clean(request.Remarks);

            await _context.SaveChangesAsync();

            var response = await BuildResponse(entry.Id);
            return response == null ? NotFound() : Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entry = await _context.StockIns.FindAsync(id);
            if (entry == null)
                return NotFound();

            _context.StockIns.Remove(entry);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : null;
        }

        private async Task<StockInResponse?> BuildResponse(int id)
        {
            var entry = await _context.StockIns
                .Include(x => x.Product)
                .Include(x => x.Brand)
                .Include(x => x.CreatedByUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            return entry == null ? null : MapResponse(entry);
        }

        private static StockInResponse MapResponse(StockIn entry)
        {
            return new StockInResponse
            {
                Id = entry.Id,
                StockInDate = entry.StockInDate,
                ProductId = entry.ProductId,
                ProductName = entry.Product?.Name ?? string.Empty,
                BrandId = entry.BrandId,
                BrandName = entry.Brand?.Name ?? string.Empty,
                Quantity = entry.Quantity,
                Remarks = entry.Remarks,
                CreatedByUserId = entry.CreatedByUserId,
                CreatedByName = entry.CreatedByUser?.FullName ?? string.Empty,
                CreatedAt = entry.CreatedAt
            };
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
