namespace SalesInvoice.DTOs
{
    public class UpdateCompanySettingRequest
    {
        public string CompanyName { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? TermsAndConditions { get; set; }
        public string? WarrantyText { get; set; }
    }

    public class CompanySettingResponse
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? LogoUrl { get; set; }
        public string? TermsAndConditions { get; set; }
        public string? WarrantyText { get; set; }
    }
}
