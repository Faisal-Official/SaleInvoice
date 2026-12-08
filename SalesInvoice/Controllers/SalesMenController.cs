using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInvoice.Data;
using SalesInvoice.Models;

namespace SalesInvoice.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SalesMenController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SalesMenController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SalesMan>>> GetSalesMen()
        {
            return await _context.SalesMen.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        }

        [HttpGet("all")]
        public async Task<ActionResult<IEnumerable<SalesMan>>> GetAllSalesMen()
        {
            return await _context.SalesMen.OrderBy(x => x.Name).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SalesMan>> GetSalesMan(int id)
        {
            var salesMan = await _context.SalesMen.FindAsync(id);
            if (salesMan == null) return NotFound();
            return salesMan;
        }

        [HttpPost]
        public async Task<ActionResult<SalesMan>> PostSalesMan(SalesMan salesMan)
        {
            salesMan.Name = salesMan.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(salesMan.Name))
                return BadRequest(new { message = "Salesman name is required." });

            if (await _context.SalesMen.AnyAsync(x => x.Name.ToLower() == salesMan.Name.ToLower()))
                return Conflict(new { message = $"Salesman '{salesMan.Name}' already exists." });

            salesMan.Phone = string.IsNullOrWhiteSpace(salesMan.Phone) ? null : salesMan.Phone.Trim();
            salesMan.CreatedAt = DateTime.Now;
            salesMan.IsActive = true;
            _context.SalesMen.Add(salesMan);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetSalesMan), new { id = salesMan.Id }, salesMan);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutSalesMan(int id, SalesMan salesMan)
        {
            if (id != salesMan.Id) return BadRequest();

            salesMan.Name = salesMan.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(salesMan.Name))
                return BadRequest(new { message = "Salesman name is required." });

            if (await _context.SalesMen.AnyAsync(x => x.Id != id && x.Name.ToLower() == salesMan.Name.ToLower()))
                return Conflict(new { message = $"Salesman '{salesMan.Name}' already exists." });

            var existing = await _context.SalesMen.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Name = salesMan.Name;
            existing.Phone = string.IsNullOrWhiteSpace(salesMan.Phone) ? null : salesMan.Phone.Trim();
            existing.IsActive = salesMan.IsActive;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSalesMan(int id)
        {
            var salesMan = await _context.SalesMen.FindAsync(id);
            if (salesMan == null) return NotFound();

            var isUsedInInvoices = await _context.Invoices
                .AsNoTracking()
                .AnyAsync(x => x.SalesManId == id);

            if (isUsedInInvoices)
                return Conflict(new { message = "This salesman cannot be deleted because it is used in existing invoices." });

            _context.SalesMen.Remove(salesMan);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}