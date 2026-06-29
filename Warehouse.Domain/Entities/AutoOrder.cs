namespace Warehouse.Domain.Entities
{
    /// <summary>
    /// Запись об автоматически созданном заказе поставщику.
    /// Содержит информацию о сработавшем правиле и результате.
    /// </summary>
    public class AutoOrder
    {
        /// <summary>
        /// Уникальный идентификатор записи.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Идентификатор товара, для которого создан заказ.
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// Идентификатор правила точки заказа, которое вызвало создание.
        /// </summary>
        public int? ReorderPointId { get; set; }

        /// <summary>
        /// Идентификатор созданной поставки (если была создана).
        /// </summary>
        public int? SupplyId { get; set; }

        /// <summary>
        /// Количество товара на момент срабатывания.
        /// </summary>
        public int StockAtTrigger { get; set; }

        /// <summary>
        /// Пороговое значение, вызвавшее срабатывание.
        /// </summary>
        public int ThresholdAtTrigger { get; set; }

        /// <summary>
        /// Заказанное количество.
        /// </summary>
        public int OrderQuantity { get; set; }

        /// <summary>
        /// Статус обработки заказа.
        /// </summary>
        public string Status { get; set; } = "Pending";

        /// <summary>
        /// Сообщение об ошибке, если заказ не был создан.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Дата и время создания записи.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Навигационные свойства
        /// <summary>
        /// Товар, для которого создан заказ.
        /// </summary>
        public virtual Product Product { get; set; } = null!;

        /// <summary>
        /// Правило точки заказа.
        /// </summary>
        public virtual ReorderPoint? ReorderPoint { get; set; }

        /// <summary>
        /// Созданная поставка.
        /// </summary>
        public virtual Supply? Supply { get; set; }
    }
}