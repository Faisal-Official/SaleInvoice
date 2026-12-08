namespace SalesInvoice.Models
{
    public class CompanySetting
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? LogoPath { get; set; }
        public string? TermsAndConditions { get; set; }
        public string? WarrantyText { get; set; }
    }
}