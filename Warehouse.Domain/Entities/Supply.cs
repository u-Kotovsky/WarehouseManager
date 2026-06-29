namespace Warehouse.Domain.Entities
{
    public class Supply
    {
        public int Id { get; set; }
        public string SupplyNumber { get; set; } = string.Empty;
        public string? SupplierName { get; set; }
        public DateTime SupplyDate { get; set; } = DateTime.UtcNow;
        public decimal? TotalAmount { get; set; }
        public string Status { get; set; } = "Created";
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public virtual ICollection<ProductMovement> Movements { get; set; } = new List<ProductMovement>();
    }
}