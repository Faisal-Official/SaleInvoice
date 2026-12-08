using Microsoft.EntityFrameworkCore;
using SalesInvoice.Models;

namespace SalesInvoice.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<SalesMan> SalesMen { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<PaymentMethod> PaymentMethods { get; set; }
        public DbSet<CompanySetting> CompanySettings { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<StockIn> StockIns { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Invoice Number unique
            modelBuilder.Entity<Invoice>()
                .HasIndex(x => x.InvoiceNumber)
                .IsUnique();

            // Username unique
            modelBuilder.Entity<User>()
                .HasIndex(x => x.Username)
                .IsUnique();

            // Decimal precision
            modelBuilder.Entity<Invoice>().Property(x => x.SubTotal).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>().Property(x => x.Discount).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>().Property(x => x.Tax).HasPrecision(18, 2);
            modelBuilder.Entity<Invoice>().Property(x => x.GrandTotal).HasPrecision(18, 2);

            modelBuilder.Entity<InvoiceItem>().Property(x => x.Rate).HasPrecision(18, 2);
            modelBuilder.Entity<InvoiceItem>().Property(x => x.Amount).HasPrecision(18, 2);

            modelBuilder.Entity<StockIn>()
                .HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}