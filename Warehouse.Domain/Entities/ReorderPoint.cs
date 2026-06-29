namespace Warehouse.Domain.Entities
{
    /// <summary>
    /// Настройка точки автоматического заказа для товара.
    /// Определяет пороговое количество, при достижении которого создаётся заказ поставщику.
    /// </summary>
    public class ReorderPoint
    {
        /// <summary>
        /// Уникальный идентификатор записи.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Идентификатор товара.
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// Пороговое количество. При остатке меньше или равном этому значению срабатывает автозаказ.
        /// </summary>
        public int ThresholdQuantity { get; set; }

        /// <summary>
        /// Количество для автоматического заказа.
        /// </summary>
        public int OrderQuantity { get; set; }

        /// <summary>
        /// Идентификатор поставщика по умолчанию (null — любой).
        /// </summary>
        public int? DefaultSupplierId { get; set; }

        /// <summary>
        /// Включена ли автоматическая обработка для данного товара.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Дата последнего срабатывания автозаказа.
        /// </summary>
        public DateTime? LastTriggeredAt { get; set; }

        /// <summary>
        /// Дата создания настройки.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Навигационные свойства
        /// <summary>
        /// Товар, к которому относится точка заказа.
        /// </summary>
        public virtual Product Product { get; set; } = null!;
    }
}