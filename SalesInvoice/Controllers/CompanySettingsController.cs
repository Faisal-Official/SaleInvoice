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
    public class CompanySettingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public CompanySettingsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<ActionResult<CompanySettingResponse>> Get()
        {
            var setting = await GetOrCreateAsync();
            return Ok(Map(setting));
        }

        [HttpPut]
        public async Task<ActionResult<CompanySettingResponse>> Update(UpdateCompanySettingRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.CompanyName))
                return BadRequest(new { message = "Company name is required." });

            var setting = await GetOrCreateAsync();
            setting.CompanyName = request.CompanyName.Trim();
            setting.Address = Clean(request.Address);
            setting.Phone = Clean(request.Phone);
            setting.Email = Clean(request.Email);
            setting.TermsAndConditions = Clean(request.TermsAndConditions);
            setting.WarrantyText = Clean(request.WarrantyText);

            await _context.SaveChangesAsync();
            return Ok(Map(setting));
        }

        [HttpPost("logo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(2 * 1024 * 1024)]
        public async Task<ActionResult<CompanySettingResponse>> UploadLogo(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select a logo image." });
            if (file.Length > 2 * 1024 * 1024)
                return BadRequest(new { message = "Logo cannot exceed 2 MB." });

            var allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { message = "Logo must be PNG, JPG, JPEG, or WEBP." });

            var setting = await GetOrCreateAsync();
            var uploadDirectory = Path.Combine(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"), "uploads", "company");
            Directory.CreateDirectory(uploadDirectory);

            var fileName = $"logo-{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(uploadDirectory, fileName);

            await using (var output = System.IO.File.Create(fullPath))
            await using (var input = file.OpenReadStream())
                await input.CopyToAsync(output);

            if (!string.IsNullOrWhiteSpace(setting.LogoPath))
            {
                var oldPath = setting.LogoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var oldFullPath = Path.Combine(_environment.ContentRootPath, "wwwroot", oldPath);
                if (System.IO.File.Exists(oldFullPath))
                    System.IO.File.Delete(oldFullPath);
            }

            setting.LogoPath = $"/uploads/company/{fileName}";
            await _context.SaveChangesAsync();

            return Ok(Map(setting));
        }

        [HttpDelete("logo")]
        public async Task<ActionResult<CompanySettingResponse>> DeleteLogo()
        {
            var setting = await GetOrCreateAsync();
            if (string.IsNullOrWhiteSpace(setting.LogoPath))
                return Ok(Map(setting));

            var relativePath = setting.LogoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var fullPath = Path.Combine(webRoot, relativePath);

            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);

            setting.LogoPath = null;
            await _context.SaveChangesAsync();
            return Ok(Map(setting));
        }

        private async Task<CompanySetting> GetOrCreateAsync()
        {
            var setting = await _context.CompanySettings.FirstOrDefaultAsync();
            if (setting != null)
                return setting;

            setting = new CompanySetting { CompanyName = "Your Company Name" };
            _context.CompanySettings.Add(setting);
            await _context.SaveChangesAsync();
            return setting;
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static CompanySettingResponse Map(CompanySetting setting)
        {
            return new CompanySettingResponse
            {
                Id = setting.Id,
                CompanyName = setting.CompanyName,
                Address = setting.Address,
                Phone = setting.Phone,
                Email = setting.Email,
                LogoUrl = setting.LogoPath,
                TermsAndConditions = setting.TermsAndConditions,
                WarrantyText = setting.WarrantyText
            };
        }
    }
}
