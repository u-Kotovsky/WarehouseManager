using Microsoft.EntityFrameworkCore;
using Warehouse.Data;
using Warehouse.Domain.Entities;

namespace Warehouse.Business
{
    /// <summary>
    /// Управляет складскими операциями: поставки, продажи, инвентаризация, перемещения.
    /// Каждый метод создаёт свой экземпляр AppDbContext для изоляции операций.
    /// </summary>
    public class InventoryManager
    {
        private readonly DbContextOptions<AppDbContext>? _options;

        /// <summary>
        /// Конструктор для production (использует OnConfiguring).
        /// </summary>
        public InventoryManager()
        {
        }

        /// <summary>
        /// Конструктор для тестов (принимает DbContextOptions).
        /// </summary>
        public InventoryManager(DbContextOptions<AppDbContext> options)
        {
            _options = options;
        }

        private AppDbContext CreateContext()
        {
            return _options != null
                ? new AppDbContext(_options)
                : new AppDbContext();
        }

        /// <summary>
        /// Возвращает общий остаток товара по всем ячейкам.
        /// </summary>
        public async Task<int> GetTotalStockAsync(int productId)
        {
            using var context = CreateContext();
            return await context.Movements
                .Where(m => m.ProductId == productId)
                .SumAsync(m => m.Quantity);
        }

        public async Task<int> GetProductStockAsync(int productId, int cellId)
        {
            using var context = CreateContext();
            return await context.Movements
                .Where(m => m.ProductId == productId && m.CellId == cellId)
                .SumAsync(m => m.Quantity);
        }

        /// <summary>
        /// Создаёт новую поставку с товарами.
        /// </summary>
        public async Task<Supply> CreateSupplyAsync(
            string supplyNumber,
            string? supplierName,
            List<SupplyItem> items,
            string? comment = null)
        {
            using var context = CreateContext();

            var supply = new Supply
            {
                SupplyNumber = supplyNumber,
                SupplierName = supplierName,
                SupplyDate = DateTime.UtcNow,
                Status = "Completed",
                Comment = comment,
                TotalAmount = 0
            };

            context.Supplies.Add(supply);
            await context.SaveChangesAsync(); // Получаем supply.Id

            decimal total = 0;
            foreach (var item in items)
            {
                var movement = new ProductMovement
                {
                    ProductId = item.ProductId,
                    CellId = item.CellId,
                    SupplyId = supply.Id,
                    Quantity = item.Quantity,
                    MovementType = "Supply",
                    UnitCost = item.UnitCost,
                    MovementDate = DateTime.UtcNow,
                    Comment = $"Поставка #{supplyNumber}"
                };
                context.Movements.Add(movement);
                total += item.Quantity * item.UnitCost;
            }

            supply.TotalAmount = total;
            await context.SaveChangesAsync();
            return supply;
        }

        /// <summary>
        /// Создаёт продажу с расчётом себестоимости по FIFO.
        /// </summary>
        public async Task<Sale> CreateSaleAsync(
            string saleNumber,
            string? customerName,
            List<SaleItem> items,
            string? comment = null)
        {
            using var context = CreateContext();

            var sale = new Sale
            {
                SaleNumber = saleNumber,
                CustomerName = customerName,
                SaleDate = DateTime.UtcNow,
                Status = "Completed",
                Comment = comment,
                TotalAmount = 0
            };

            context.Sales.Add(sale);
            await context.SaveChangesAsync(); // Получаем sale.Id

            decimal total = 0;
            foreach (var item in items)
            {
                // Проверяем остаток
                int stock = await context.Movements
                    .Where(m => m.ProductId == item.ProductId && m.CellId == item.CellId)
                    .SumAsync(m => m.Quantity);

                if (stock < item.Quantity)
                    throw new InvalidOperationException(
                        $"Недостаточно товара (ID: {item.ProductId}) в ячейке (ID: {item.CellId}). " +
                        $"Остаток: {stock}, запрошено: {item.Quantity}");

                // Рассчитываем себестоимость по FIFO
                decimal cost = await CalculateFifoCostInternalAsync(context, item.ProductId, item.Quantity);

                var movement = new ProductMovement
                {
                    ProductId = item.ProductId,
                    CellId = item.CellId,
                    SaleId = sale.Id,
                    Quantity = -item.Quantity, // Отрицательное для расхода
                    MovementType = "Sale",
                    UnitCost = cost,
                    MovementDate = DateTime.UtcNow,
                    Comment = $"Продажа #{saleNumber}"
                };
                context.Movements.Add(movement);
                total += item.Quantity * item.SalePrice;
            }

            sale.TotalAmount = total;
            await context.SaveChangesAsync();

            // Проверяем необходимость автоматического заказа
            var autoOrderService = new AutoOrderService();
            await autoOrderService.CheckAndCreateOrderAsync(items[0].ProductId);

            return sale;
        }

        /// <summary>
        /// Корректирует остаток товара в ячейке до фактического количества.
        /// </summary>
        public async Task AdjustStockAsync(
            int productId,
            int cellId,
            int actualQuantity,
            string? comment = null)
        {
            using var context = CreateContext();

            int currentStock = await context.Movements
                .Where(m => m.ProductId == productId && m.CellId == cellId)
                .SumAsync(m => m.Quantity);

            int difference = actualQuantity - currentStock;
            if (difference == 0) return;

            var movement = new ProductMovement
            {
                ProductId = productId,
                CellId = cellId,
                Quantity = difference,
                MovementType = "Adjustment",
                MovementDate = DateTime.UtcNow,
                Comment = comment ?? $"Инвентаризация: {(difference > 0 ? "+" : "")}{difference}"
            };

            context.Movements.Add(movement);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Перемещает товар между ячейками.
        /// </summary>
        public async Task MoveProductAsync(
            int productId,
            int sourceCellId,
            int targetCellId,
            int quantity)
        {
            if (quantity <= 0)
                throw new ArgumentException("Количество должно быть положительным.", nameof(quantity));

            if (sourceCellId == targetCellId)
                throw new ArgumentException("Исходная и целевая ячейки должны различаться.");

            using var context = CreateContext();

            // Проверяем остаток в исходной ячейке
            int sourceStock = await context.Movements
                .Where(m => m.ProductId == productId && m.CellId == sourceCellId)
                .SumAsync(m => m.Quantity);

            if (sourceStock < quantity)
                throw new InvalidOperationException(
                    $"Недостаточно товара в исходной ячейке. Остаток: {sourceStock}, запрошено: {quantity}");

            // Списание с исходной ячейки
            var outMovement = new ProductMovement
            {
                ProductId = productId,
                CellId = sourceCellId,
                Quantity = -quantity,
                MovementType = "Transfer",
                MovementDate = DateTime.UtcNow,
                Comment = $"Перемещение в ячейку {targetCellId}"
            };

            // Оприходование в целевую ячейку
            var inMovement = new ProductMovement
            {
                ProductId = productId,
                CellId = targetCellId,
                Quantity = quantity,
                MovementType = "Transfer",
                MovementDate = DateTime.UtcNow,
                Comment = $"Перемещение из ячейки {sourceCellId}"
            };

            context.Movements.AddRange(outMovement, inMovement);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Рассчитывает себестоимость единицы товара по методу FIFO.
        /// </summary>
        public async Task<decimal> CalculateFifoCostAsync(int productId, int quantity)
        {
            using var context = CreateContext();
            return await CalculateFifoCostInternalAsync(context, productId, quantity);
        }

        /// <summary>
        /// Внутренний метод расчёта FIFO (использует переданный контекст).
        /// </summary>
        private static async Task<decimal> CalculateFifoCostInternalAsync(
            AppDbContext context,
            int productId,
            int quantity)
        {
            // Получаем все партии поставок в хронологическом порядке
            var supplies = await context.Movements
                .Where(m => m.ProductId == productId &&
                            m.MovementType == "Supply" &&
                            m.Quantity > 0)
                .OrderBy(m => m.MovementDate)
                .ToListAsync();

            decimal totalCost = 0;
            int remaining = quantity;

            foreach (var supply in supplies)
            {
                if (remaining <= 0) break;

                int taken = Math.Min(supply.Quantity, remaining);
                totalCost += taken * (supply.UnitCost ?? 0);
                remaining -= taken;
            }

            if (remaining > 0)
                throw new InvalidOperationException(
                    $"Недостаточно данных для расчёта себестоимости FIFO. " +
                    $"Не хватает {remaining} ед. товара (ID: {productId}).");

            return totalCost / quantity;
        }

        /// <summary>
        /// Возвращает список товаров с остатком ниже точки заказа.
        /// </summary>
        public async Task<IEnumerable<CriticalStockEntry>> GetCriticalStockAsync()
        {
            using var context = CreateContext();

            // Load all products with their categories
            var products = await context.Products
                .Include(p => p.Category)
                .ToListAsync();

            var critical = new List<CriticalStockEntry>();

            foreach (var product in products)
            {
                // Calculate stock directly in the SAME context
                int stock = await context.Movements
                    .Where(m => m.ProductId == product.Id)
                    .SumAsync(m => m.Quantity);

                // Check if below reorder level
                if (stock < product.ReorderLevel)
                {
                    critical.Add(new CriticalStockEntry
                    {
                        Product = product,
                        CurrentStock = stock,
                        Shortage = product.ReorderLevel - stock
                    });
                }
            }

            return critical.OrderByDescending(c => c.Shortage);
        }

        /// <summary>
        /// Формирует полный отчёт о критических остатках.
        /// </summary>
        public async Task<CriticalStockReport> GetCriticalStockReportAsync()
        {
            var criticalEntries = await GetCriticalStockAsync();
            var criticalList = criticalEntries.ToList();

            using var context = CreateContext();
            int totalProducts = await context.Products.CountAsync();

            return new CriticalStockReport
            {
                ReportDate = DateTime.UtcNow,
                TotalProducts = totalProducts,
                CriticalProductsCount = criticalList.Count,
                TotalShortage = criticalList.Sum(c => c.Shortage),
                Items = criticalList.Select(c => new CriticalStockReportItem
                {
                    ProductId = c.Product.Id,
                    Article = c.Product.Article,
                    Name = c.Product.Name,
                    Category = c.Product.Category?.Name ?? "Без категории",
                    CurrentStock = c.CurrentStock,
                    ReorderLevel = c.Product.ReorderLevel,
                    Shortage = c.Shortage,
                    PercentageOfReorder = c.Product.ReorderLevel > 0
                        ? (decimal)c.CurrentStock / c.Product.ReorderLevel * 100
                        : 0
                }).ToList()
            };
        }

        /// <summary>
        /// Проверяет, находится ли товар в критическом состоянии.
        /// </summary>
        public async Task<bool> IsProductCriticalAsync(int productId)
        {
            using var context = CreateContext();

            var product = await context.Products.FindAsync(productId);
            if (product == null) return false;

            int stock = await context.Movements
                .Where(m => m.ProductId == productId)
                .SumAsync(m => m.Quantity);

            return stock < product.ReorderLevel;
        }

        /// <summary>
        /// Возвращает статистику по всем продуктам.
        /// </summary>
        public async Task<(int totalProducts, int totalStock, int lowStockCount)> GetStatisticsAsync()
        {
            using var context = CreateContext();

            int totalProducts = await context.Products.CountAsync();
            int totalStock = await context.Movements.SumAsync(m => m.Quantity);
            int lowStockCount = (await GetCriticalStockAsync()).Count();

            return (totalProducts, totalStock, lowStockCount);
        }

        // ==================== DTO ====================

        /// <summary>
        /// Данные для создания позиции поставки.
        /// </summary>
        public class SupplyItem
        {
            public int ProductId { get; set; }
            public int CellId { get; set; }
            public int Quantity { get; set; }
            public decimal UnitCost { get; set; }
        }

        /// <summary>
        /// Данные для создания позиции продажи.
        /// </summary>
        public class SaleItem
        {
            public int ProductId { get; set; }
            public int CellId { get; set; }
            public int Quantity { get; set; }
            public decimal SalePrice { get; set; }
        }

        /// <summary>
        /// Запись о критическом остатке.
        /// </summary>
        public class CriticalStockEntry
        {
            public Product Product { get; set; } = null!;
            public int CurrentStock { get; set; }
            public int Shortage { get; set; }
        }

        /// <summary>
        /// Полный отчёт о критических остатках.
        /// </summary>
        public class CriticalStockReport
        {
            public DateTime ReportDate { get; set; }
            public int TotalProducts { get; set; }
            public int CriticalProductsCount { get; set; }
            public int TotalShortage { get; set; }
            public decimal CriticalPercentage =>
                TotalProducts > 0
                    ? (decimal)CriticalProductsCount / TotalProducts * 100
                    : 0;
            public List<CriticalStockReportItem> Items { get; set; } = new();
        }

        /// <summary>
        /// Элемент отчёта о критическом остатке.
        /// </summary>
        public class CriticalStockReportItem
        {
            public int ProductId { get; set; }
            public string Article { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public int CurrentStock { get; set; }
            public int ReorderLevel { get; set; }
            public int Shortage { get; set; }
            public decimal PercentageOfReorder { get; set; }
        }
    }
}