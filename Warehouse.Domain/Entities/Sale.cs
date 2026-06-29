namespace Warehouse.Domain.Entities
{
    public class Sale
    {
        public int Id { get; set; }
        public string SaleNumber { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public DateTime SaleDate { get; set; } = DateTime.UtcNow;
        public decimal? TotalAmount { get; set; }
        public string Status { get; set; } = "Created";
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public virtual ICollection<ProductMovement> Movements { get; set; } = new List<ProductMovement>();
    }
}