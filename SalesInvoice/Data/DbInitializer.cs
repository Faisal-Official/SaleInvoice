using SalesInvoice.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace SalesInvoice.Data
{
    public static class DbInitializer
    {
        public static void Initialize(ApplicationDbContext context)
        {
            if (!context.PaymentMethods.Any())
            {
                context.PaymentMethods.AddRange(
                    new PaymentMethod { Name = "Cash", IsActive = true },
                    new PaymentMethod { Name = "Bank Transfer", IsActive = true },
                    new PaymentMethod { Name = "Credit", IsActive = true },
                    new PaymentMethod { Name = "Cheque", IsActive = true });
            }

            var passwordHasher = new PasswordHasher<User>();
            var adminUser = context.Users.FirstOrDefault(x => x.Username == "admin");
            if (adminUser == null)
            {
                context.Users.Add(new User
                {
                    FullName = "Administrator",
                    Username = "admin",
                    PasswordHash = passwordHasher.HashPassword(null!, "Admin@123"),
                    PlainPassword = "Admin@123",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                });
            }
            else if (adminUser.PasswordHash == "Admin@123")
            {
                adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, "Admin@123");
                adminUser.PlainPassword = "Admin@123";
            }

            if (!context.CompanySettings.Any())
            {
                context.CompanySettings.Add(new CompanySetting
                {
                    CompanyName = "Your Company Name",
                    Address = "Your Company Address",
                    Phone = "0300-0000000",
                    Email = "info@yourcompany.com",
                    TermsAndConditions = "1. Goods once sold will not be taken back.\n2. Payment should be made within due date.",
                    WarrantyText = "Warranty as per manufacturer policy."
                });
            }

            if (!context.SalesMen.Any())
            {
                context.SalesMen.Add(new SalesMan
                {
                    Name = "Default Salesman",
                    Phone = "0300-1234567",
                    IsActive = true
                });
            }

            context.SaveChanges();
        }
    }
}