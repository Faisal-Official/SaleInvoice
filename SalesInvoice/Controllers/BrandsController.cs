using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using SalesInvoice.Data;
using SalesInvoice.Models;

namespace SalesInvoice.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class BrandsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BrandsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<ActionResult<object>> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select an Excel file." });
            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { message = "Only .xlsx Excel files are supported." });
            if (file.Length > 10 * 1024 * 1024)
                return BadRequest(new { message = "Excel file cannot exceed 10 MB." });

            try
            {
                await using var stream = file.OpenReadStream();
                using var workbook = new XLWorkbook(stream);
                var worksheet = workbook.Worksheet(1);
                var headerRow = worksheet.Row(1);

                var nameColumn = FindColumn(headerRow, "Name", "Brand", "BrandName");
                if (nameColumn == 0)
                    return BadRequest(new { message = "Excel must contain a 'Name' or 'Brand' column." });

                var existingNames = await _context.Brands
                    .Where(x => x.IsActive)
                    .Select(x => x.Name.ToLower())
                    .ToHashSetAsync();

                var added = 0;
                var skipped = 0;
                var addedNames = new List<string>();
                var skippedNames = new List<string>();
                var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var row in worksheet.RowsUsed().Skip(1))
                {
                    var name = row.Cell(nameColumn).GetString().Trim();
                    if (string.IsNullOrWhiteSpace(name))
                        continue;

                    if (existingNames.Contains(name.ToLower()) || !seenInFile.Add(name))
                    {
                        skipped++;
                        skippedNames.Add(name);
                        continue;
                    }

                    _context.Brands.Add(new Brand
                    {
                        Name = name,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    });
                    existingNames.Add(name.ToLower());
                    addedNames.Add(name);
                    added++;
                }

                await _context.SaveChangesAsync();
                return Ok(new
                {
                    added,
                    skipped,
                    addedNames,
                    skippedNames,
                    message = $"Brand Excel upload completed. Added: {added}, Duplicate/skipped: {skipped}."
                });
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
            {
                return BadRequest(new { message = "Invalid or damaged Excel file.", detail = ex.Message });
            }
        }

        [HttpGet("template")]
        public IActionResult DownloadTemplate()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.AddWorksheet("Brands");
            worksheet.Cell(1, 1).Value = "Name";
            worksheet.Cell(2, 1).Value = "Michelin";
            worksheet.Cell(3, 1).Value = "Bridgestone";
            var range = worksheet.RangeUsed();
            if (range != null)
                range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Brands_Template.xlsx");
        }

        // GET: api/Brands
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Brand>>> GetBrands()
        {
            return await _context.Brands.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        }

        // GET: api/Brands/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Brand>> GetBrand(int id)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null) return NotFound();
            return brand;
        }

        // POST: api/Brands
        [HttpPost]
        public async Task<ActionResult<Brand>> PostBrand(Brand brand)
        {
            brand.Name = brand.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(brand.Name))
                return BadRequest(new { message = "Brand name is required." });

            var exists = await _context.Brands
                .AnyAsync(x => x.IsActive && x.Name.ToLower() == brand.Name.ToLower());
            if (exists)
                return Conflict(new { message = $"Brand '{brand.Name}' already exists." });

            brand.CreatedAt = DateTime.Now;
            brand.IsActive = true;
            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetBrand), new { id = brand.Id }, brand);
        }

        // PUT: api/Brands/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutBrand(int id, Brand brand)
        {
            if (id != brand.Id) return BadRequest();

            _context.Entry(brand).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/Brands/5 (Soft Delete)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBrand(int id)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null) return NotFound();

            brand.IsActive = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static int FindColumn(IXLRow headerRow, params string[] names)
        {
            foreach (var cell in headerRow.CellsUsed())
            {
                var header = cell.GetString().Trim();
                if (names.Any(x => string.Equals(x, header, StringComparison.OrdinalIgnoreCase)))
                    return cell.Address.ColumnNumber;
            }

            return 0;
        }
    }
}