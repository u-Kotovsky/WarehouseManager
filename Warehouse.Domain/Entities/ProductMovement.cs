namespace Warehouse.Domain.Entities
{
    public class ProductMovement
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int CellId { get; set; }
        public int? SupplyId { get; set; }
        public int? SaleId { get; set; }
        public int Quantity { get; set; }
        public string MovementType { get; set; } = string.Empty; // Supply, Sale, Adjustment, Transfer
        public decimal? UnitCost { get; set; }
        public DateTime MovementDate { get; set; } = DateTime.UtcNow;
        public string? Comment { get; set; }
        public virtual Product Product { get; set; } = null!;
        public virtual WarehouseCell Cell { get; set; } = null!;
        public virtual Supply? Supply { get; set; }
        public virtual Sale? Sale { get; set; }
    }
}