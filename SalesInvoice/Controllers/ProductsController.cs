using ClosedXML.Excel;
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
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
        {
            return await _context.Products.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return product;
        }

        [HttpPost]
        public async Task<ActionResult<Product>> PostProduct(Product product)
        {
            product.Name = product.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(product.Name))
                return BadRequest(new { message = "Product or size name is required." });

            var exists = await _context.Products
                .AnyAsync(x => x.IsActive && x.Name.ToLower() == product.Name.ToLower());
            if (exists)
                return Conflict(new { message = $"Product '{product.Name}' already exists." });

            product.CreatedAt = DateTime.Now;
            product.IsActive = true;
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutProduct(int id, Product product)
        {
            if (id != product.Id) return BadRequest();
            _context.Entry(product).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            product.IsActive = false;
            await _context.SaveChangesAsync();
            return NoContent();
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

                var nameColumn = FindColumn(headerRow, "Name", "Size", "Product", "ProductName");
                if (nameColumn == 0)
                    return BadRequest(new { message = "Excel must contain a 'Name', 'Size', or 'Product' column." });

                var descriptionColumn = FindColumn(headerRow, "Description", "Details");
                var existingNames = await _context.Products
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

                    var description = descriptionColumn == 0
                        ? null
                        : row.Cell(descriptionColumn).GetString().Trim();

                    _context.Products.Add(new Product
                    {
                        Name = name,
                        Description = string.IsNullOrWhiteSpace(description) ? null : description,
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
                    message = $"Product Excel upload completed. Added: {added}, Duplicate/skipped: {skipped}."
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
            var worksheet = workbook.AddWorksheet("Products");
            worksheet.Cell(1, 1).Value = "Name";
            worksheet.Cell(1, 2).Value = "Description";
            worksheet.Cell(2, 1).Value = "195/65R15";
            worksheet.Cell(2, 2).Value = "Example tyre size";
            worksheet.Cell(3, 1).Value = "205/55R16";
            worksheet.Cell(3, 2).Value = "Example tyre size";
            var range = worksheet.RangeUsed();
            if (range != null)
                range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Products_Template.xlsx");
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