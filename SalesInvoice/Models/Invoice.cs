namespace SalesInvoice.Models
{
    public class Invoice
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;   // INV-2026-12-0001
        public DateTime InvoiceDate { get; set; }

        public int SalesManId { get; set; }
        public SalesMan? SalesMan { get; set; }

        public int PaymentMethodId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }

        public int CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }

        public decimal SubTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal GrandTotal { get; set; }

        public string? Remarks { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<InvoiceItem> InvoiceItems { get; set; } = new();
    }
}