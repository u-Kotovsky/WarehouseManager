using Microsoft.EntityFrameworkCore;
using Warehouse.Domain.Entities;

namespace Warehouse.Data
{
    /// <summary>
    /// Seeds the database with initial test data.
    /// Checks for existing records before inserting to avoid duplicates.
    /// </summary>
    public static class DataSeeder
    {
        public static async Task SeedAsync(AppDbContext context, Action<bool, string?> callback)
        {
            // Only seed if database is empty
            if (await context.Products.AnyAsync())
                return;

            await SeedCategoriesAsync(context);
            await SeedProductsAsync(context);
            await SeedWarehouseCellsAsync(context);
            await SeedSuppliesAsync(context);
            await SeedSalesAsync(context);
            await SeedProductMovementsAsync(context);
            await SeedReorderPointsAsync(context);

            await context.SaveChangesAsync();

            callback?.Invoke(true, "all good probably");
        }

        private static async Task SeedReorderPointsAsync(AppDbContext context)
        {
            var products = await context.Products.ToDictionaryAsync(p => p.Article);

            var reorderPoints = new List<ReorderPoint>
            {
                new()
                {
                    ProductId = products["EL-001"].Id,
                    ThresholdQuantity = 5,
                    OrderQuantity = 10,
                    IsActive = true
                },
                new()
                {
                    ProductId = products["FD-001"].Id,
                    ThresholdQuantity = 100,
                    OrderQuantity = 200,
                    IsActive = true
                },
                new()
                {
                    ProductId = products["OF-001"].Id,
                    ThresholdQuantity = 300,
                    OrderQuantity = 500,
                    IsActive = true
                }
            };

            await context.ReorderPoints.AddRangeAsync(reorderPoints);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds categories.
        /// </summary>
        private static async Task SeedCategoriesAsync(AppDbContext context)
        {
            var categories = new List<Category>
            {
                new() { Name = "Электроника", Description = "Бытовая и компьютерная техника" },
                new() { Name = "Одежда", Description = "Мужская и женская одежда" },
                new() { Name = "Продукты", Description = "Бакалея и напитки" },
                new() { Name = "Канцтовары", Description = "Офисные принадлежности" }
            };

            await context.Categories.AddRangeAsync(categories);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds products with references to categories.
        /// </summary>
        private static async Task SeedProductsAsync(AppDbContext context)
        {
            var categories = await context.Categories.ToListAsync();
            var electronicsId = categories.First(c => c.Name == "Электроника").Id;
            var clothingId = categories.First(c => c.Name == "Одежда").Id;
            var foodId = categories.First(c => c.Name == "Продукты").Id;
            var officeId = categories.First(c => c.Name == "Канцтовары").Id;

            var products = new List<Product>
            {
                new()
                {
                    Article = "EL-001",
                    Name = "Ноутбук ASUS Vivobook",
                    Description = "15.6\" IPS, Ryzen 5",
                    CategoryId = electronicsId,
                    ReorderLevel = 5,
                    UnitOfMeasure = "шт"
                },
                new()
                {
                    Article = "EL-002",
                    Name = "Смартфон Samsung Galaxy A54",
                    Description = "6.4\" AMOLED, 128GB",
                    CategoryId = electronicsId,
                    ReorderLevel = 10,
                    UnitOfMeasure = "шт"
                },
                new()
                {
                    Article = "CL-001",
                    Name = "Куртка мужская зимняя",
                    Description = "Размеры S-XXL",
                    CategoryId = clothingId,
                    ReorderLevel = 20,
                    UnitOfMeasure = "шт"
                },
                new()
                {
                    Article = "CL-002",
                    Name = "Джинсы женские",
                    Description = "Синие, размер 42-48",
                    CategoryId = clothingId,
                    ReorderLevel = 30,
                    UnitOfMeasure = "шт"
                },
                new()
                {
                    Article = "FD-001",
                    Name = "Макароны твердых сортов",
                    Description = "500 г",
                    CategoryId = foodId,
                    ReorderLevel = 100,
                    UnitOfMeasure = "уп"
                },
                new()
                {
                    Article = "FD-002",
                    Name = "Чай черный Greenfield",
                    Description = "100 пакетиков",
                    CategoryId = foodId,
                    ReorderLevel = 50,
                    UnitOfMeasure = "уп"
                },
                new()
                {
                    Article = "OF-001",
                    Name = "Бумага офисная A4",
                    Description = "500 листов, 80 г/м2",
                    CategoryId = officeId,
                    ReorderLevel = 200,
                    UnitOfMeasure = "пач"
                },
                new()
                {
                    Article = "OF-002",
                    Name = "Ручка шариковая синяя",
                    Description = "Набор 10 шт",
                    CategoryId = officeId,
                    ReorderLevel = 150,
                    UnitOfMeasure = "наб"
                }
            };

            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds warehouse cells.
        /// </summary>
        private static async Task SeedWarehouseCellsAsync(AppDbContext context)
        {
            var cells = new List<WarehouseCell>
            {
                new() { Code = "A-01", Name = "Стеллаж A, полка 1", Capacity = 200, Location = "Зона А" },
                new() { Code = "A-02", Name = "Стеллаж A, полка 2", Capacity = 150, Location = "Зона А" },
                new() { Code = "B-01", Name = "Стеллаж B, нижняя полка", Capacity = 300, Location = "Зона B" },
                new() { Code = "B-02", Name = "Стеллаж B, верхняя полка", Capacity = 250, Location = "Зона B" }
            };

            await context.Cells.AddRangeAsync(cells);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds supplies (incoming shipments).
        /// </summary>
        private static async Task SeedSuppliesAsync(AppDbContext context)
        {
            var supplies = new List<Supply>
            {
                new()
                {
                    SupplyNumber = "SUP-20250101",
                    SupplierName = "ООО ТехноМаркет",
                    SupplyDate = new DateTime(2025, 1, 15, 10, 30, 0),
                    TotalAmount = 350000.00m,
                    Status = "Completed",
                    Comment = "Квартальная поставка электроники"
                },
                new()
                {
                    SupplyNumber = "SUP-20250102",
                    SupplierName = "ИП Иванов А.А.",
                    SupplyDate = new DateTime(2025, 2, 20, 14, 0, 0),
                    TotalAmount = 120000.00m,
                    Status = "Completed",
                    Comment = "Поставка одежды"
                },
                new()
                {
                    SupplyNumber = "SUP-20250103",
                    SupplierName = "ООО ПродуктОпт",
                    SupplyDate = new DateTime(2025, 3, 5, 9, 15, 0),
                    TotalAmount = 45000.00m,
                    Status = "Completed",
                    Comment = "Бакалея"
                },
                new()
                {
                    SupplyNumber = "SUP-20250104",
                    SupplierName = "Канцлер-М",
                    SupplyDate = new DateTime(2025, 4, 1, 11, 0, 0),
                    TotalAmount = 25000.00m,
                    Status = "Completed",
                    Comment = "Офисные товары"
                }
            };

            await context.Supplies.AddRangeAsync(supplies);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds sales (outgoing orders).
        /// </summary>
        private static async Task SeedSalesAsync(AppDbContext context)
        {
            var sales = new List<Sale>
            {
                new()
                {
                    SaleNumber = "SALE-20250101",
                    CustomerName = "Розничный магазин \"Электроник\"",
                    SaleDate = new DateTime(2025, 1, 20, 16, 0, 0),
                    TotalAmount = 280000.00m,
                    Status = "Completed",
                    Comment = "Оптовая продажа"
                },
                new()
                {
                    SaleNumber = "SALE-20250102",
                    CustomerName = "ИП Петров",
                    SaleDate = new DateTime(2025, 2, 25, 12, 30, 0),
                    TotalAmount = 150000.00m,
                    Status = "Completed",
                    Comment = "Одежда для перепродажи"
                },
                new()
                {
                    SaleNumber = "SALE-20250103",
                    CustomerName = "ООО Столовая №5",
                    SaleDate = new DateTime(2025, 3, 10, 10, 0, 0),
                    TotalAmount = 35000.00m,
                    Status = "Completed",
                    Comment = "Продукты для общепита"
                },
                new()
                {
                    SaleNumber = "SALE-20250104",
                    CustomerName = "ООО БизнесЛайн",
                    SaleDate = new DateTime(2025, 4, 5, 15, 45, 0),
                    TotalAmount = 18000.00m,
                    Status = "Completed",
                    Comment = "Канцтовары для офиса"
                }
            };

            await context.Sales.AddRangeAsync(sales);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Seeds product movements (supplies, sales, adjustments, transfers).
        /// </summary>
        private static async Task SeedProductMovementsAsync(AppDbContext context)
        {
            // Load all related entities by their natural keys or IDs
            var products = await context.Products.ToDictionaryAsync(p => p.Article);
            var cells = await context.Cells.ToDictionaryAsync(c => c.Code);
            var supplies = await context.Supplies.ToDictionaryAsync(s => s.SupplyNumber);
            var sales = await context.Sales.ToDictionaryAsync(s => s.SaleNumber);

            var movements = new List<ProductMovement>();

            // ---- SUPPLY MOVEMENTS ----
            // SUP-20250101: Electronics
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["EL-001"].Id,
                    CellId = cells["A-01"].Id,
                    SupplyId = supplies["SUP-20250101"].Id,
                    Quantity = 10,
                    MovementType = "Supply",
                    UnitCost = 35000.00m,
                    MovementDate = new DateTime(2025, 1, 15, 10, 30, 0),
                    Comment = "Ноутбуки на стеллаж A-01"
                },
                new ProductMovement
                {
                    ProductId = products["EL-002"].Id,
                    CellId = cells["A-01"].Id,
                    SupplyId = supplies["SUP-20250101"].Id,
                    Quantity = 20,
                    MovementType = "Supply",
                    UnitCost = 7500.00m,
                    MovementDate = new DateTime(2025, 1, 15, 10, 30, 0),
                    Comment = "Смартфоны на стеллаж A-01"
                }
            });

            // SUP-20250102: Clothing
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["CL-001"].Id,
                    CellId = cells["A-02"].Id,
                    SupplyId = supplies["SUP-20250102"].Id,
                    Quantity = 50,
                    MovementType = "Supply",
                    UnitCost = 2000.00m,
                    MovementDate = new DateTime(2025, 2, 20, 14, 0, 0),
                    Comment = "Куртки на A-02"
                },
                new ProductMovement
                {
                    ProductId = products["CL-002"].Id,
                    CellId = cells["A-02"].Id,
                    SupplyId = supplies["SUP-20250102"].Id,
                    Quantity = 80,
                    MovementType = "Supply",
                    UnitCost = 800.00m,
                    MovementDate = new DateTime(2025, 2, 20, 14, 0, 0),
                    Comment = "Джинсы на A-02"
                }
            });

            // SUP-20250103: Food
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["FD-001"].Id,
                    CellId = cells["B-01"].Id,
                    SupplyId = supplies["SUP-20250103"].Id,
                    Quantity = 200,
                    MovementType = "Supply",
                    UnitCost = 50.00m,
                    MovementDate = new DateTime(2025, 3, 5, 9, 15, 0),
                    Comment = "Макароны на B-01"
                },
                new ProductMovement
                {
                    ProductId = products["FD-002"].Id,
                    CellId = cells["B-01"].Id,
                    SupplyId = supplies["SUP-20250103"].Id,
                    Quantity = 150,
                    MovementType = "Supply",
                    UnitCost = 120.00m,
                    MovementDate = new DateTime(2025, 3, 5, 9, 15, 0),
                    Comment = "Чай на B-01"
                }
            });

            // SUP-20250104: Office supplies
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["OF-001"].Id,
                    CellId = cells["B-02"].Id,
                    SupplyId = supplies["SUP-20250104"].Id,
                    Quantity = 500,
                    MovementType = "Supply",
                    UnitCost = 150.00m,
                    MovementDate = new DateTime(2025, 4, 1, 11, 0, 0),
                    Comment = "Бумага на B-02"
                },
                new ProductMovement
                {
                    ProductId = products["OF-002"].Id,
                    CellId = cells["B-02"].Id,
                    SupplyId = supplies["SUP-20250104"].Id,
                    Quantity = 300,
                    MovementType = "Supply",
                    UnitCost = 30.00m,
                    MovementDate = new DateTime(2025, 4, 1, 11, 0, 0),
                    Comment = "Ручки на B-02"
                }
            });

            // ---- SALE MOVEMENTS ----
            // SALE-20250101: Sold electronics
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["EL-001"].Id,
                    CellId = cells["A-01"].Id,
                    SaleId = sales["SALE-20250101"].Id,
                    Quantity = -5,
                    MovementType = "Sale",
                    UnitCost = 35000.00m,
                    MovementDate = new DateTime(2025, 1, 20, 16, 0, 0),
                    Comment = "Продажа ноутбуков"
                },
                new ProductMovement
                {
                    ProductId = products["EL-002"].Id,
                    CellId = cells["A-01"].Id,
                    SaleId = sales["SALE-20250101"].Id,
                    Quantity = -10,
                    MovementType = "Sale",
                    UnitCost = 7500.00m,
                    MovementDate = new DateTime(2025, 1, 20, 16, 0, 0),
                    Comment = "Продажа смартфонов"
                }
            });

            // SALE-20250102: Sold clothing
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["CL-001"].Id,
                    CellId = cells["A-02"].Id,
                    SaleId = sales["SALE-20250102"].Id,
                    Quantity = -20,
                    MovementType = "Sale",
                    UnitCost = 2000.00m,
                    MovementDate = new DateTime(2025, 2, 25, 12, 30, 0),
                    Comment = "Продажа курток"
                },
                new ProductMovement
                {
                    ProductId = products["CL-002"].Id,
                    CellId = cells["A-02"].Id,
                    SaleId = sales["SALE-20250102"].Id,
                    Quantity = -30,
                    MovementType = "Sale",
                    UnitCost = 800.00m,
                    MovementDate = new DateTime(2025, 2, 25, 12, 30, 0),
                    Comment = "Продажа джинсов"
                }
            });

            // SALE-20250103: Sold food
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["FD-001"].Id,
                    CellId = cells["B-01"].Id,
                    SaleId = sales["SALE-20250103"].Id,
                    Quantity = -100,
                    MovementType = "Sale",
                    UnitCost = 50.00m,
                    MovementDate = new DateTime(2025, 3, 10, 10, 0, 0),
                    Comment = "Продажа макарон"
                },
                new ProductMovement
                {
                    ProductId = products["FD-002"].Id,
                    CellId = cells["B-01"].Id,
                    SaleId = sales["SALE-20250103"].Id,
                    Quantity = -50,
                    MovementType = "Sale",
                    UnitCost = 120.00m,
                    MovementDate = new DateTime(2025, 3, 10, 10, 0, 0),
                    Comment = "Продажа чая"
                }
            });

            // SALE-20250104: Sold office supplies
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["OF-001"].Id,
                    CellId = cells["B-02"].Id,
                    SaleId = sales["SALE-20250104"].Id,
                    Quantity = -200,
                    MovementType = "Sale",
                    UnitCost = 150.00m,
                    MovementDate = new DateTime(2025, 4, 5, 15, 45, 0),
                    Comment = "Продажа бумаги"
                },
                new ProductMovement
                {
                    ProductId = products["OF-002"].Id,
                    CellId = cells["B-02"].Id,
                    SaleId = sales["SALE-20250104"].Id,
                    Quantity = -100,
                    MovementType = "Sale",
                    UnitCost = 30.00m,
                    MovementDate = new DateTime(2025, 4, 5, 15, 45, 0),
                    Comment = "Продажа ручек"
                }
            });

            // ---- ADJUSTMENT MOVEMENTS ----
            // Surplus: found 2 extra laptops
            movements.Add(new ProductMovement
            {
                ProductId = products["EL-001"].Id,
                CellId = cells["A-01"].Id,
                Quantity = 2,
                MovementType = "Adjustment",
                UnitCost = null,
                MovementDate = new DateTime(2025, 2, 1, 8, 0, 0),
                Comment = "Излишек при инвентаризации"
            });

            // Shortage: 5 macaroni packs damaged
            movements.Add(new ProductMovement
            {
                ProductId = products["FD-001"].Id,
                CellId = cells["B-01"].Id,
                Quantity = -5,
                MovementType = "Adjustment",
                UnitCost = null,
                MovementDate = new DateTime(2025, 3, 15, 13, 0, 0),
                Comment = "Порча товара"
            });

            // ---- TRANSFER MOVEMENTS ----
            // Move 10 smartphones from A-01 to B-01
            movements.AddRange(new[]
            {
                new ProductMovement
                {
                    ProductId = products["EL-002"].Id,
                    CellId = cells["A-01"].Id,
                    Quantity = -10,
                    MovementType = "Transfer",
                    UnitCost = null,
                    MovementDate = new DateTime(2025, 2, 10, 11, 30, 0),
                    Comment = "Перемещение на B-01"
                },
                new ProductMovement
                {
                    ProductId = products["EL-002"].Id,
                    CellId = cells["B-01"].Id,
                    Quantity = 10,
                    MovementType = "Transfer",
                    UnitCost = null,
                    MovementDate = new DateTime(2025, 2, 10, 11, 30, 0),
                    Comment = "Перемещение с A-01"
                }
            });

            await context.Movements.AddRangeAsync(movements);
        }

        /// <summary>
        /// Entry point: call this from application startup.
        /// Example: await DataSeeder.SeedAsync(dbContext);
        /// </summary>
    }
}