namespace SalesInvoice.Models
{
    public class StockIn
    {
        public int Id { get; set; }
        public DateTime StockInDate { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int BrandId { get; set; }
        public Brand? Brand { get; set; }

        public int Quantity { get; set; }
        public string? Remarks { get; set; }

        public int CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}