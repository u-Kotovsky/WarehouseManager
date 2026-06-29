using Microsoft.EntityFrameworkCore;
using Warehouse.Data;
using Warehouse.Domain.Entities;

namespace Warehouse.Business
{
    /// <summary>
    /// Сервис автоматического создания заказов поставщику при достижении точки заказа.
    /// Проверяет остатки после каждой продажи и создаёт заказ при необходимости.
    /// </summary>
    public class AutoOrderService
    {
        private readonly InventoryManager _inventoryManager;
        private readonly DbContextOptions<AppDbContext>? _options;

        public AutoOrderService()
        {
            _inventoryManager = new InventoryManager();
        }

        public AutoOrderService(DbContextOptions<AppDbContext> options)
        {
            _options = options;
            _inventoryManager = new InventoryManager(options);
        }

        private AppDbContext CreateContext()
        {
            return _options != null
                ? new AppDbContext(_options)
                : new AppDbContext();
        }


        /// <summary>
        /// Проверяет остаток товара после продажи и создаёт автоматический заказ,
        /// если остаток опустился до порогового значения или ниже.
        /// </summary>
        /// <param name="productId">Идентификатор проданного товара.</param>
        /// <returns>Созданная запись AutoOrder или null, если заказ не требовался.</returns>
        public async Task<AutoOrder?> CheckAndCreateOrderAsync(int productId)
        {
            using var context = CreateContext();

            // Получаем активные правила для товара
            var reorderPoints = await context.ReorderPoints
                .Where(r => r.ProductId == productId && r.IsActive)
                .ToListAsync();

            if (reorderPoints.Count == 0)
                return null;

            // Получаем текущий общий остаток по всем ячейкам
            int currentStock = await _inventoryManager.GetTotalStockAsync(productId);

            // Проверяем каждое правило
            foreach (var rule in reorderPoints)
            {
                // Проверяем: остаток <= порогового значения
                if (currentStock <= rule.ThresholdQuantity)
                {
                    // Проверяем, не было ли уже недавнего заказа (защита от дублирования)
                    var recentOrder = await context.AutoOrders
                        .Where(a => a.ProductId == productId &&
                                    a.ReorderPointId == rule.Id &&
                                    a.CreatedAt > DateTime.UtcNow.AddHours(-1))
                        .OrderByDescending(a => a.CreatedAt)
                        .FirstOrDefaultAsync();

                    if (recentOrder != null)
                        return null; // Заказ уже создан недавно

                    // Создаём запись об автоматическом заказе
                    var autoOrder = new AutoOrder
                    {
                        ProductId = productId,
                        ReorderPointId = rule.Id,
                        StockAtTrigger = currentStock,
                        ThresholdAtTrigger = rule.ThresholdQuantity,
                        OrderQuantity = rule.OrderQuantity,
                        Status = "Created"
                    };

                    try
                    {
                        // Пытаемся создать реальную поставку
                        var supply = await _inventoryManager.CreateSupplyAsync(
                            $"AUTO-{DateTime.Now:yyyyMMdd-HHmmss}",
                            "Автоматический заказ",
                            new List<InventoryManager.SupplyItem>
                            {
                                new()
                                {
                                    ProductId = productId,
                                    CellId = await GetDefaultCellAsync(context, productId),
                                    Quantity = rule.OrderQuantity,
                                    UnitCost = await GetLastUnitCostAsync(context, productId)
                                }
                            },
                            $"Автозаказ: остаток {currentStock} <= порог {rule.ThresholdQuantity}");

                        autoOrder.SupplyId = supply.Id;
                    }
                    catch (Exception ex)
                    {
                        autoOrder.Status = "Failed";
                        autoOrder.ErrorMessage = ex.Message;
                    }

                    context.AutoOrders.Add(autoOrder);

                    // Обновляем дату последнего срабатывания правила
                    rule.LastTriggeredAt = DateTime.UtcNow;

                    await context.SaveChangesAsync();
                    return autoOrder;
                }
            }

            return null;
        }

        /// <summary>
        /// Проверяет все товары на достижение точки заказа.
        /// </summary>
        /// <returns>Список созданных автоматических заказов.</returns>
        public async Task<List<AutoOrder>> CheckAllProductsAsync()
        {
            var result = new List<AutoOrder>();

            using var context = CreateContext();
            var activeProducts = await context.ReorderPoints
                .Where(r => r.IsActive)
                .Select(r => r.ProductId)
                .Distinct()
                .ToListAsync();

            foreach (var productId in activeProducts)
            {
                var order = await CheckAndCreateOrderAsync(productId);
                if (order != null)
                    result.Add(order);
            }

            return result;
        }

        /// <summary>
        /// Создаёт или обновляет правило точки заказа для товара.
        /// </summary>
        /// <param name="productId">Идентификатор товара.</param>
        /// <param name="thresholdQuantity">Пороговое количество.</param>
        /// <param name="orderQuantity">Количество для заказа.</param>
        /// <param name="supplierId">Идентификатор поставщика по умолчанию.</param>
        /// <returns>Созданное или обновлённое правило.</returns>
        public async Task<ReorderPoint> SetReorderPointAsync(
            int productId,
            int thresholdQuantity,
            int orderQuantity,
            int? supplierId = null)
        {
            using var context = CreateContext();

            var existing = await context.ReorderPoints
                .FirstOrDefaultAsync(r => r.ProductId == productId);

            if (existing != null)
            {
                existing.ThresholdQuantity = thresholdQuantity;
                existing.OrderQuantity = orderQuantity;
                existing.DefaultSupplierId = supplierId;
                existing.IsActive = true;
            }
            else
            {
                existing = new ReorderPoint
                {
                    ProductId = productId,
                    ThresholdQuantity = thresholdQuantity,
                    OrderQuantity = orderQuantity,
                    DefaultSupplierId = supplierId,
                    IsActive = true
                };
                context.ReorderPoints.Add(existing);
            }

            await context.SaveChangesAsync();
            return existing;
        }

        /// <summary>
        /// Отключает автоматический заказ для товара.
        /// </summary>
        /// <param name="productId">Идентификатор товара.</param>
        public async Task DisableReorderPointAsync(int productId)
        {
            using var context = CreateContext();

            var rules = await context.ReorderPoints
                .Where(r => r.ProductId == productId)
                .ToListAsync();

            foreach (var rule in rules)
                rule.IsActive = false;

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Получает историю автоматических заказов.
        /// </summary>
        /// <param name="productId">Идентификатор товара (null — все).</param>
        /// <param name="maxRecords">Максимальное количество записей.</param>
        /// <returns>Список записей авто-заказов.</returns>
        public async Task<List<AutoOrder>> GetAutoOrderHistoryAsync(
            int? productId = null,
            int maxRecords = 100)
        {
            using var context = CreateContext();

            var query = context.AutoOrders
                .Include(a => a.Product)
                .Include(a => a.Supply)
                .AsQueryable();

            if (productId.HasValue)
                query = query.Where(a => a.ProductId == productId.Value);

            return await query
                .OrderByDescending(a => a.CreatedAt)
                .Take(maxRecords)
                .ToListAsync();
        }

        /// <summary>
        /// Возвращает ячейку по умолчанию для товара (первая с остатком или любая).
        /// </summary>
        private static async Task<int> GetDefaultCellAsync(AppDbContext context, int productId)
        {
            // Ищем ячейку, где есть остаток товара
            var cellWithStock = await context.Movements
                .Where(m => m.ProductId == productId)
                .GroupBy(m => m.CellId)
                .Select(g => new { CellId = g.Key, Stock = g.Sum(m => m.Quantity) })
                .Where(x => x.Stock > 0)
                .OrderByDescending(x => x.Stock)
                .FirstOrDefaultAsync();

            if (cellWithStock != null)
                return cellWithStock.CellId;

            // Иначе — первая доступная ячейка
            var firstCell = await context.Cells.FirstOrDefaultAsync();
            if (firstCell != null)
                return firstCell.Id;

            throw new InvalidOperationException("Нет доступных ячеек для автозаказа.");
        }

        /// <summary>
        /// Возвращает последнюю закупочную цену товара.
        /// </summary>
        private static async Task<decimal> GetLastUnitCostAsync(AppDbContext context, int productId)
        {
            var lastSupply = await context.Movements
                .Where(m => m.ProductId == productId &&
                            m.MovementType == "Supply" &&
                            m.UnitCost.HasValue)
                .OrderByDescending(m => m.MovementDate)
                .FirstOrDefaultAsync();

            return lastSupply?.UnitCost ?? 0m;
        }
    }
}