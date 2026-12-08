namespace SalesInvoice.DTOs
{
    public class CreateStockInRequest
    {
        public DateTime? StockInDate { get; set; }
        public int ProductId { get; set; }
        public int BrandId { get; set; }
        public int Quantity { get; set; }
        public string? Remarks { get; set; }
    }

    public class UpdateStockInRequest
    {
        public DateTime StockInDate { get; set; }
        public int ProductId { get; set; }
        public int BrandId { get; set; }
        public int Quantity { get; set; }
        public string? Remarks { get; set; }
    }

    public class StockInResponse
    {
        public int Id { get; set; }
        public DateTime StockInDate { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int BrandId { get; set; }
        public string BrandName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string? Remarks { get; set; }
        public int CreatedByUserId { get; set; }
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
