using System.Xml;
using Microsoft.EntityFrameworkCore;
using Warehouse.Data;

namespace Warehouse.Business
{
    /// <summary>
    /// Сервис для генерации отчётов и экспорта данных в XML.
    /// Использует InventoryManager для получения данных и формирует XML-документы.
    /// </summary>
    public class ReportService
    {
        private readonly InventoryManager _inventoryManager;

        public ReportService()
        {
            _inventoryManager = new InventoryManager();
        }

        /// <summary>
        /// Экспортирует полный список товаров с текущими остатками в XML.
        /// </summary>
        /// <returns>XML-строка с данными о товарах.</returns>
        public async Task<string> ExportProductsToXmlAsync()
        {
            using var context = new AppDbContext();

            var products = await context.Products
                .Include(p => p.Category)
                .OrderBy(p => p.Article)
                .ToListAsync();

            var doc = new XmlDocument();

            // XML-декларация
            var declaration = doc.CreateXmlDeclaration("1.0", "UTF-8", null);
            doc.AppendChild(declaration);

            // Корневой элемент
            var root = doc.CreateElement("Products");
            root.SetAttribute("ExportDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            root.SetAttribute("TotalCount", products.Count.ToString());
            doc.AppendChild(root);

            foreach (var product in products)
            {
                int stock = await _inventoryManager.GetTotalStockAsync(product.Id);

                var productElement = doc.CreateElement("Product");

                // Основные атрибуты
                productElement.SetAttribute("Id", product.Id.ToString());
                productElement.SetAttribute("Article", product.Article);
                productElement.SetAttribute("Name", product.Name);
                productElement.SetAttribute("Category", product.Category?.Name ?? "Без категории");
                productElement.SetAttribute("UnitOfMeasure", product.UnitOfMeasure);

                // Складская информация
                productElement.SetAttribute("CurrentStock", stock.ToString());
                productElement.SetAttribute("ReorderLevel", product.ReorderLevel.ToString());

                // Статус
                string status = stock switch
                {
                    0 => "OutOfStock",
                    _ when stock < product.ReorderLevel => "BelowReorder",
                    _ => "Normal"
                };
                productElement.SetAttribute("Status", status);

                // Недостача (если есть)
                if (stock < product.ReorderLevel)
                {
                    productElement.SetAttribute("Shortage", (product.ReorderLevel - stock).ToString());
                }

                root.AppendChild(productElement);
            }

            return doc.OuterXml;
        }

        /// <summary>
        /// Экспортирует отчёт о критических остатках в XML.
        /// Включает только товары, остаток которых ниже точки заказа.
        /// </summary>
        /// <returns>XML-строка с данными о критических остатках.</returns>
        public async Task<string> ExportCriticalStockToXmlAsync()
        {
            var criticalItems = await _inventoryManager.GetCriticalStockAsync();
            var criticalList = criticalItems.ToList();

            var doc = new XmlDocument();

            // XML-декларация
            var declaration = doc.CreateXmlDeclaration("1.0", "UTF-8", null);
            doc.AppendChild(declaration);

            // Корневой элемент
            var root = doc.CreateElement("CriticalStockReport");
            root.SetAttribute("ReportDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            root.SetAttribute("CriticalCount", criticalList.Count.ToString());
            root.SetAttribute("TotalShortage", criticalList.Sum(c => c.Shortage).ToString());
            doc.AppendChild(root);

            // Сводная информация
            var summary = doc.CreateElement("Summary");
            summary.SetAttribute("GeneratedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            summary.SetAttribute("CriticalProducts", criticalList.Count.ToString());
            summary.SetAttribute("TotalShortage", criticalList.Sum(c => c.Shortage).ToString());
            summary.SetAttribute("OutOfStockCount", criticalList.Count(c => c.CurrentStock == 0).ToString());
            root.AppendChild(summary);

            // Список товаров
            var itemsElement = doc.CreateElement("Items");

            foreach (var entry in criticalList)
            {
                var itemElement = doc.CreateElement("Product");

                // Идентификация
                itemElement.SetAttribute("Id", entry.Product.Id.ToString());
                itemElement.SetAttribute("Article", entry.Product.Article);
                itemElement.SetAttribute("Name", entry.Product.Name);
                itemElement.SetAttribute("Category", entry.Product.Category?.Name ?? "Без категории");

                // Состояние запасов
                itemElement.SetAttribute("CurrentStock", entry.CurrentStock.ToString());
                itemElement.SetAttribute("ReorderLevel", entry.Product.ReorderLevel.ToString());
                itemElement.SetAttribute("Shortage", entry.Shortage.ToString());

                // Процент от нормы
                decimal percentage = entry.Product.ReorderLevel > 0
                    ? (decimal)entry.CurrentStock / entry.Product.ReorderLevel * 100
                    : 0;
                itemElement.SetAttribute("PercentageOfReorder", $"{percentage:F1}%");

                // Статус
                string status = entry.CurrentStock switch
                {
                    0 => "OutOfStock",
                    _ when entry.CurrentStock <= entry.Product.ReorderLevel / 4 => "Critical",
                    _ => "BelowReorder"
                };
                itemElement.SetAttribute("Status", status);

                itemsElement.AppendChild(itemElement);
            }

            root.AppendChild(itemsElement);

            return doc.OuterXml;
        }

        /// <summary>
        /// Генерирует XML-заказ для поставщика на основе критических остатков.
        /// Автоматически добавляет 20% страхового запаса к недостаче.
        /// </summary>
        /// <returns>XML-строка с заказом поставщику.</returns>
        public async Task<string> GenerateSupplierOrderXmlAsync()
        {
            var criticalItems = await _inventoryManager.GetCriticalStockAsync();
            var criticalList = criticalItems.ToList();

            var doc = new XmlDocument();

            // XML-декларация
            var declaration = doc.CreateXmlDeclaration("1.0", "UTF-8", null);
            doc.AppendChild(declaration);

            // Корневой элемент - заказ
            var order = doc.CreateElement("SupplierOrder");
            order.SetAttribute("OrderNumber", $"ORD-{DateTime.Now:yyyyMMdd-HHmmss}");
            order.SetAttribute("OrderDate", DateTime.Now.ToString("yyyy-MM-dd"));
            order.SetAttribute("GeneratedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            order.SetAttribute("TotalItems", criticalList.Count.ToString());
            doc.AppendChild(order);

            // Информация о заказе
            var header = doc.CreateElement("OrderHeader");
            header.SetAttribute("SupplierName", "Поставщик"); // Можно заменить на выбор из списка
            header.SetAttribute("Status", "Draft");
            header.SetAttribute("TotalPositions", criticalList.Count.ToString());

            int totalQuantity = criticalList.Sum(c => c.Shortage + (int)(c.Shortage * 0.2));
            header.SetAttribute("TotalQuantity", totalQuantity.ToString());
            order.AppendChild(header);

            // Позиции заказа
            var items = doc.CreateElement("OrderItems");

            foreach (var entry in criticalList)
            {
                var item = doc.CreateElement("OrderItem");

                // Номер позиции
                item.SetAttribute("LineNumber", (criticalList.IndexOf(entry) + 1).ToString());

                // Товар
                item.SetAttribute("ProductArticle", entry.Product.Article);
                item.SetAttribute("ProductName", entry.Product.Name);
                item.SetAttribute("Category", entry.Product.Category?.Name ?? "Без категории");
                item.SetAttribute("UnitOfMeasure", entry.Product.UnitOfMeasure);

                // Текущее состояние
                item.SetAttribute("CurrentStock", entry.CurrentStock.ToString());
                item.SetAttribute("ReorderLevel", entry.Product.ReorderLevel.ToString());
                item.SetAttribute("Shortage", entry.Shortage.ToString());

                // Заказываемое количество (недостача + 20% запас)
                int orderQuantity = entry.Shortage + (int)(entry.Shortage * 0.2);
                item.SetAttribute("OrderQuantity", orderQuantity.ToString());
                item.SetAttribute("BufferPercentage", "20%");

                // Обоснование
                var reason = doc.CreateElement("Reason");
                reason.InnerText = $"Текущий остаток: {entry.CurrentStock} {entry.Product.UnitOfMeasure}, " +
                                  $"точка заказа: {entry.Product.ReorderLevel} {entry.Product.UnitOfMeasure}, " +
                                  $"недостача: {entry.Shortage} {entry.Product.UnitOfMeasure}";
                item.AppendChild(reason);

                items.AppendChild(item);
            }

            order.AppendChild(items);

            return doc.OuterXml;
        }

        /// <summary>
        /// Экспортирует историю движений товара в XML.
        /// </summary>
        /// <param name="productId">ID товара (null - все товары).</param>
        /// <param name="startDate">Начальная дата (null - без ограничения).</param>
        /// <param name="endDate">Конечная дата (null - без ограничения).</param>
        /// <returns>XML-строка с историей движений.</returns>
        public async Task<string> ExportMovementsToXmlAsync(
            int? productId = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            using var context = new AppDbContext();

            var query = context.Movements
                .Include(m => m.Product)
                .Include(m => m.Cell)
                .AsQueryable();

            if (productId.HasValue)
                query = query.Where(m => m.ProductId == productId.Value);

            if (startDate.HasValue)
                query = query.Where(m => m.MovementDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(m => m.MovementDate <= endDate.Value);

            var movements = await query
                .OrderByDescending(m => m.MovementDate)
                .Take(1000) // Ограничение для производительности
                .ToListAsync();

            var doc = new XmlDocument();

            var declaration = doc.CreateXmlDeclaration("1.0", "UTF-8", null);
            doc.AppendChild(declaration);

            var root = doc.CreateElement("ProductMovements");
            root.SetAttribute("ExportDate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            root.SetAttribute("Count", movements.Count.ToString());

            if (productId.HasValue)
                root.SetAttribute("ProductId", productId.Value.ToString());
            if (startDate.HasValue)
                root.SetAttribute("StartDate", startDate.Value.ToString("yyyy-MM-dd"));
            if (endDate.HasValue)
                root.SetAttribute("EndDate", endDate.Value.ToString("yyyy-MM-dd"));

            doc.AppendChild(root);

            foreach (var movement in movements)
            {
                var movementElement = doc.CreateElement("Movement");

                movementElement.SetAttribute("Id", movement.Id.ToString());
                movementElement.SetAttribute("ProductArticle", movement.Product?.Article ?? "?");
                movementElement.SetAttribute("ProductName", movement.Product?.Name ?? "?");
                movementElement.SetAttribute("CellCode", movement.Cell?.Code ?? "?");
                movementElement.SetAttribute("Quantity", movement.Quantity.ToString());
                movementElement.SetAttribute("MovementType", movement.MovementType);
                movementElement.SetAttribute("UnitCost", movement.UnitCost?.ToString("F2") ?? "N/A");
                movementElement.SetAttribute("Date", movement.MovementDate.ToString("yyyy-MM-dd HH:mm:ss"));

                if (!string.IsNullOrEmpty(movement.Comment))
                    movementElement.SetAttribute("Comment", movement.Comment);

                root.AppendChild(movementElement);
            }

            return doc.OuterXml;
        }

        /// <summary>
        /// Экспортирует сводную статистику склада в XML.
        /// </summary>
        /// <returns>XML-строка со статистикой.</returns>
        public async Task<string> ExportStatisticsToXmlAsync()
        {
            var criticalItems = await _inventoryManager.GetCriticalStockAsync();
            var criticalList = criticalItems.ToList();

            using var context = new AppDbContext();

            int totalProducts = await context.Products.CountAsync();
            int totalCells = await context.Cells.CountAsync();
            int totalMovements = await context.Movements.CountAsync();
            int totalSupplies = await context.Supplies.CountAsync();
            int totalSales = await context.Sales.CountAsync();
            int totalStock = await context.Movements.SumAsync(m => m.Quantity);

            var doc = new XmlDocument();

            var declaration = doc.CreateXmlDeclaration("1.0", "UTF-8", null);
            doc.AppendChild(declaration);

            var root = doc.CreateElement("WarehouseStatistics");
            root.SetAttribute("GeneratedAt", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            doc.AppendChild(root);

            // Общая информация
            var general = doc.CreateElement("General");
            general.SetAttribute("TotalProducts", totalProducts.ToString());
            general.SetAttribute("TotalCells", totalCells.ToString());
            general.SetAttribute("TotalMovements", totalMovements.ToString());
            general.SetAttribute("TotalSupplies", totalSupplies.ToString());
            general.SetAttribute("TotalSales", totalSales.ToString());
            general.SetAttribute("TotalStock", totalStock.ToString());
            root.AppendChild(general);

            // Критические остатки
            var critical = doc.CreateElement("CriticalStock");
            critical.SetAttribute("Count", criticalList.Count.ToString());
            critical.SetAttribute("TotalShortage", criticalList.Sum(c => c.Shortage).ToString());
            critical.SetAttribute("OutOfStock", criticalList.Count(c => c.CurrentStock == 0).ToString());
            critical.SetAttribute("Percentage",
                totalProducts > 0
                    ? $"{(decimal)criticalList.Count / totalProducts * 100:F1}%"
                    : "0%");
            root.AppendChild(critical);

            // По категориям
            var byCategory = await context.Products
                .Include(p => p.Category)
                .GroupBy(p => p.Category.Name ?? "Без категории")
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            var categoriesElement = doc.CreateElement("Categories");
            foreach (var cat in byCategory)
            {
                var catElement = doc.CreateElement("Category");
                catElement.SetAttribute("Name", cat.Category);
                catElement.SetAttribute("ProductCount", cat.Count.ToString());
                categoriesElement.AppendChild(catElement);
            }
            root.AppendChild(categoriesElement);

            return doc.OuterXml;
        }
    }
}