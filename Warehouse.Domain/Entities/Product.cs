namespace Warehouse.Domain.Entities
{
    public class Product
    {
        public int Id { get; set; }
        public string Article { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CategoryId { get; set; }
        public int ReorderLevel { get; set; } = 10;
        public string UnitOfMeasure { get; set; } = "pcs";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public virtual Category Category { get; set; } = null!;
        public virtual ICollection<ProductMovement> Movements { get; set; } = new List<ProductMovement>();
    }
}