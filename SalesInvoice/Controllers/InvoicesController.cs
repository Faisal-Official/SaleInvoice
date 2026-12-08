using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInvoice.Data;
using SalesInvoice.DTOs;
using SalesInvoice.Models;
using SalesInvoice.Services;

namespace SalesInvoice.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class InvoicesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly InvoiceExportService _exportService;

        public InvoicesController(ApplicationDbContext context, InvoiceExportService exportService)
        {
            _context = context;
            _exportService = exportService;
        }

        [HttpPost]
        public async Task<ActionResult<InvoiceResponse>> Create(CreateInvoiceRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
                return BadRequest(new { message = "At least one invoice item is required." });

            if (request.Discount < 0 || request.Tax < 0)
                return BadRequest(new { message = "Discount and tax cannot be negative." });

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == userId && x.IsActive);
            if (user == null)
                return Unauthorized();

            var salesMan = await _context.SalesMen.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.SalesManId && x.IsActive);
            if (salesMan == null)
                return BadNotFound("Salesman not found or inactive.");

            var paymentMethod = await _context.PaymentMethods.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.PaymentMethodId && x.IsActive);
            if (paymentMethod == null)
                return BadNotFound("Payment method not found or inactive.");

            var productIds = request.Items.Select(x => x.ProductId).Distinct().ToList();
            var brandIds = request.Items.Select(x => x.BrandId).Distinct().ToList();

            var products = await _context.Products.AsNoTracking()
                .Where(x => productIds.Contains(x.Id) && x.IsActive)
                .ToDictionaryAsync(x => x.Id);
            var brands = await _context.Brands.AsNoTracking()
                .Where(x => brandIds.Contains(x.Id) && x.IsActive)
                .ToDictionaryAsync(x => x.Id);

            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                    return BadRequest(new { message = "Item quantity must be greater than zero." });
                if (item.Rate < 0)
                    return BadRequest(new { message = "Item rate cannot be negative." });
                if (!products.ContainsKey(item.ProductId))
                    return BadNotFound($"Product {item.ProductId} not found or inactive.");
                if (!brands.ContainsKey(item.BrandId))
                    return BadNotFound($"Brand {item.BrandId} not found or inactive.");
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                var invoiceDate = request.InvoiceDate == default ? DateTime.Now : request.InvoiceDate;
                var month = invoiceDate.Month.ToString("00");
                var year = invoiceDate.Year.ToString("0000");
                var prefix = $"{month}-{year}-";

                var numbers = await _context.Invoices.AsNoTracking()
                    .Where(x => x.InvoiceNumber.StartsWith(prefix))
                    .Select(x => x.InvoiceNumber)
                    .ToListAsync();

                var nextSerial = 1;
                foreach (var number in numbers)
                {
                    var serialText = number.Substring(prefix.Length);
                    if (int.TryParse(serialText, out var serial) && serial >= nextSerial)
                        nextSerial = serial + 1;
                }

                var subTotal = request.Items.Sum(x => x.Quantity * x.Rate);
                if (request.Discount > subTotal)
                    return BadRequest(new { message = "Discount cannot be greater than subtotal." });

                var invoice = new Invoice
                {
                    InvoiceNumber = prefix + nextSerial.ToString("000"),
                    InvoiceDate = invoiceDate,
                    SalesManId = salesMan.Id,
                    PaymentMethodId = paymentMethod.Id,
                    CreatedByUserId = user.Id,
                    SubTotal = subTotal,
                    Discount = request.Discount,
                    Tax = request.Tax,
                    GrandTotal = subTotal - request.Discount + request.Tax,
                    Remarks = request.Remarks?.Trim(),
                    CreatedAt = DateTime.Now
                };

                foreach (var item in request.Items)
                {
                    invoice.InvoiceItems.Add(new InvoiceItem
                    {
                        ProductId = item.ProductId,
                        BrandId = item.BrandId,
                        Quantity = item.Quantity,
                        Rate = item.Rate,
                        Amount = item.Quantity * item.Rate
                    });
                }

                _context.Invoices.Add(invoice);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var response = await BuildResponse(invoice.Id);
                return response == null ? NotFound() : Ok(response);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Invoice could not be created due to a numbering conflict. Please try again." });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<InvoiceResponse>> GetById(int id)
        {
            var response = await BuildResponse(id);
            return response == null ? NotFound() : Ok(response);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvoiceResponse>>> GetList(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int? createdByUserId)
        {
            var query = _context.Invoices
                .Include(x => x.SalesMan)
                .Include(x => x.PaymentMethod)
                .Include(x => x.CreatedByUser)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Product)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Brand)
                .AsNoTracking()
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.InvoiceDate >= fromDate.Value.Date);

            if (toDate.HasValue)
            {
                var inclusiveEnd = toDate.Value.Date.AddDays(1);
                query = query.Where(x => x.InvoiceDate < inclusiveEnd);
            }

            if (createdByUserId.HasValue)
                query = query.Where(x => x.CreatedByUserId == createdByUserId.Value);

            var invoices = await query
                .OrderByDescending(x => x.InvoiceDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            return Ok(invoices.Select(MapResponse));
        }

        private async Task<InvoiceResponse?> BuildResponse(int invoiceId)
        {
            var invoice = await _context.Invoices
                .Include(x => x.SalesMan)
                .Include(x => x.PaymentMethod)
                .Include(x => x.CreatedByUser)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Product)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Brand)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == invoiceId);

            return invoice == null ? null : MapResponse(invoice);
        }

        private static InvoiceResponse MapResponse(Invoice invoice)
        {
            return new InvoiceResponse
            {
                Id = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                InvoiceDate = invoice.InvoiceDate,
                SalesManId = invoice.SalesManId,
                SalesManName = invoice.SalesMan?.Name ?? string.Empty,
                PaymentMethodId = invoice.PaymentMethodId,
                PaymentMethodName = invoice.PaymentMethod?.Name ?? string.Empty,
                CreatedByName = invoice.CreatedByUser?.FullName ?? string.Empty,
                SubTotal = invoice.SubTotal,
                Discount = invoice.Discount,
                Tax = invoice.Tax,
                GrandTotal = invoice.GrandTotal,
                Remarks = invoice.Remarks,
                CreatedAt = invoice.CreatedAt,
                Items = invoice.InvoiceItems.Select(item => new InvoiceItemResponse
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.Product?.Name ?? string.Empty,
                    BrandId = item.BrandId,
                    BrandName = item.Brand?.Name ?? string.Empty,
                    Quantity = item.Quantity,
                    Rate = item.Rate,
                    Amount = item.Amount
                }).ToList()
            };
        }

        private ActionResult<InvoiceResponse> BadNotFound(string message)
        {
            return NotFound(new { message });
        }

        [HttpGet("export/pdf")]
        public async Task<IActionResult> ExportToPdf(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var query = _context.Invoices
                .Include(x => x.SalesMan)
                .Include(x => x.PaymentMethod)
                .Include(x => x.CreatedByUser)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Product)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Brand)
                .AsNoTracking()
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.InvoiceDate >= fromDate.Value.Date);

            if (toDate.HasValue)
            {
                var inclusiveEnd = toDate.Value.Date.AddDays(1);
                query = query.Where(x => x.InvoiceDate < inclusiveEnd);
            }

            var invoices = await query
                .OrderByDescending(x => x.InvoiceDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            var stream = await _exportService.ExportToPdfAsync(invoices.Select(MapResponse).ToList());

            return File(stream, "application/pdf", "invoices.pdf");
        }

        [HttpGet("export/excel")]
        public async Task<IActionResult> ExportToExcel(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var query = _context.Invoices
                .Include(x => x.SalesMan)
                .Include(x => x.PaymentMethod)
                .Include(x => x.CreatedByUser)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Product)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Brand)
                .AsNoTracking()
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(x => x.InvoiceDate >= fromDate.Value.Date);

            if (toDate.HasValue)
            {
                var inclusiveEnd = toDate.Value.Date.AddDays(1);
                query = query.Where(x => x.InvoiceDate < inclusiveEnd);
            }

            var invoices = await query
                .OrderByDescending(x => x.InvoiceDate)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            var stream = await _exportService.ExportToExcelAsync(invoices.Select(MapResponse).ToList());

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "invoices.xlsx");
        }

        [HttpGet("{id:int}/pdf")]
        public async Task<IActionResult> ExportPdf(int id, [FromQuery] int format = 1, [FromQuery] string paper = "A4")
        {
            if (format is < 1 or > 3)
                return BadRequest(new { message = "Format must be 1, 2, or 3." });

            if (!IsSupportedPaper(paper))
                return BadRequest(new { message = "Paper must be A4, A5, or Thermal." });

            var invoice = await BuildResponse(id);
            if (invoice == null)
                return NotFound();

            var bytes = await _exportService.GeneratePdfAsync(new List<InvoiceResponse> { invoice }, format, paper);
            return File(bytes, "application/pdf", $"Invoice-{invoice.InvoiceNumber}.pdf");
        }

        [HttpGet("{id:int}/excel")]
        public async Task<IActionResult> ExportExcel(int id)
        {
            var invoice = await BuildResponse(id);
            if (invoice == null)
                return NotFound();

            var bytes = await _exportService.GenerateExcelAsync(new List<InvoiceResponse> { invoice });
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Invoice-{invoice.InvoiceNumber}.xlsx");
        }

        [HttpGet("bulk/pdf")]
        public async Task<IActionResult> ExportBulkPdf(
            [FromQuery] DateTime? date,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int format = 1,
            [FromQuery] string paper = "A4")
        {
            if (format is < 1 or > 3)
                return BadRequest(new { message = "Format must be 1, 2, or 3." });

            if (!IsSupportedPaper(paper))
                return BadRequest(new { message = "Paper must be A4, A5, or Thermal." });

            var invoices = await GetInvoicesForExport(date, fromDate, toDate);
            if (invoices.Count == 0)
                return NotFound(new { message = "No invoices found for the selected date range." });

            var bytes = await _exportService.GeneratePdfAsync(invoices, format, paper);
            var fileName = date.HasValue
                ? $"Invoices-{date.Value:yyyy-MM-dd}.pdf"
                : $"Invoices-{(fromDate ?? DateTime.Today):yyyy-MM-dd}-to-{(toDate ?? DateTime.Today):yyyy-MM-dd}.pdf";

            return File(bytes, "application/pdf", fileName);
        }

        [HttpGet("bulk/excel")]
        public async Task<IActionResult> ExportBulkExcel(
            [FromQuery] DateTime? date,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
        {
            var invoices = await GetInvoicesForExport(date, fromDate, toDate);
            if (invoices.Count == 0)
                return NotFound(new { message = "No invoices found for the selected date range." });

            var bytes = await _exportService.GenerateExcelAsync(invoices);
            var fileName = date.HasValue
                ? $"Invoices-{date.Value:yyyy-MM-dd}.xlsx"
                : $"Invoices-{(fromDate ?? DateTime.Today):yyyy-MM-dd}-to-{(toDate ?? DateTime.Today):yyyy-MM-dd}.xlsx";

            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        private async Task<List<InvoiceResponse>> GetInvoicesForExport(
            DateTime? date,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.Invoices
                .Include(x => x.SalesMan)
                .Include(x => x.PaymentMethod)
                .Include(x => x.CreatedByUser)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Product)
                .Include(x => x.InvoiceItems).ThenInclude(x => x.Brand)
                .AsNoTracking()
                .AsQueryable();

            if (date.HasValue)
            {
                var start = date.Value.Date;
                var end = start.AddDays(1);
                query = query.Where(x => x.InvoiceDate >= start && x.InvoiceDate < end);
            }
            else
            {
                if (fromDate.HasValue)
                    query = query.Where(x => x.InvoiceDate >= fromDate.Value.Date);

                if (toDate.HasValue)
                {
                    var inclusiveEnd = toDate.Value.Date.AddDays(1);
                    query = query.Where(x => x.InvoiceDate < inclusiveEnd);
                }
            }

            var invoices = await query
                .OrderBy(x => x.InvoiceDate)
                .ThenBy(x => x.Id)
                .ToListAsync();

            return invoices.Select(MapResponse).ToList();
        }

        private static bool IsSupportedPaper(string paper)
        {
            return paper.Equals("A4", StringComparison.OrdinalIgnoreCase)
                || paper.Equals("A5", StringComparison.OrdinalIgnoreCase)
                || paper.Equals("Thermal", StringComparison.OrdinalIgnoreCase);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<InvoiceResponse>> Update(int id, CreateInvoiceRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
                return BadRequest(new { message = "At least one invoice item is required." });

            if (request.Discount < 0 || request.Tax < 0)
                return BadRequest(new { message = "Discount and tax cannot be negative." });

            var invoice = await _context.Invoices
                .Include(x => x.InvoiceItems)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (invoice == null)
                return NotFound();

            var salesMan = await _context.SalesMen.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.SalesManId && x.IsActive);
            if (salesMan == null)
                return NotFound(new { message = "Salesman not found or inactive." });

            var paymentMethod = await _context.PaymentMethods.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.PaymentMethodId && x.IsActive);
            if (paymentMethod == null)
                return NotFound(new { message = "Payment method not found or inactive." });

            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                    return BadRequest(new { message = "Item quantity must be greater than zero." });
                if (item.Rate < 0)
                    return BadRequest(new { message = "Item rate cannot be negative." });

                if (!await _context.Products.AnyAsync(x => x.Id == item.ProductId && x.IsActive))
                    return NotFound(new { message = $"Product {item.ProductId} not found or inactive." });

                if (!await _context.Brands.AnyAsync(x => x.Id == item.BrandId && x.IsActive))
                    return NotFound(new { message = $"Brand {item.BrandId} not found or inactive." });
            }

            var subTotal = request.Items.Sum(x => x.Quantity * x.Rate);
            if (request.Discount > subTotal)
                return BadRequest(new { message = "Discount cannot be greater than subtotal." });

            invoice.InvoiceDate = request.InvoiceDate == default ? invoice.InvoiceDate : request.InvoiceDate;
            invoice.SalesManId = salesMan.Id;
            invoice.PaymentMethodId = paymentMethod.Id;
            invoice.SubTotal = subTotal;
            invoice.Discount = request.Discount;
            invoice.Tax = request.Tax;
            invoice.GrandTotal = subTotal - request.Discount + request.Tax;
            invoice.Remarks = request.Remarks?.Trim();

            _context.InvoiceItems.RemoveRange(invoice.InvoiceItems);
            await _context.SaveChangesAsync();

            invoice.InvoiceItems = request.Items.Select(item => new InvoiceItem
            {
                InvoiceId = invoice.Id,
                ProductId = item.ProductId,
                BrandId = item.BrandId,
                Quantity = item.Quantity,
                Rate = item.Rate,
                Amount = item.Quantity * item.Rate
            }).ToList();

            await _context.SaveChangesAsync();

            var response = await BuildResponse(invoice.Id);
            return response == null ? NotFound() : Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var invoice = await _context.Invoices
                .Include(x => x.InvoiceItems)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (invoice == null)
                return NotFound();

            _context.InvoiceItems.RemoveRange(invoice.InvoiceItems);
            _context.Invoices.Remove(invoice);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
