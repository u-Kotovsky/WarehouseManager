namespace Warehouse.Domain.Entities
{
    public class WarehouseCell
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? Name { get; set; }
        public int Capacity { get; set; } = 1000;
        public string? Location { get; set; }
        public virtual ICollection<ProductMovement> Movements { get; set; } = new List<ProductMovement>();
    }
}