using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Warehouse.Business;
using Warehouse.Data;
using Warehouse.Domain.Entities;

namespace Warehouse.Tests
{
    [TestFixture]
    public class InventoryManagerTests
    {
        private DbContextOptions<AppDbContext> _options = null!;
        private InventoryManager _manager = null!;

        /// <summary>
        /// Создаёт новый InMemory контекст для каждого теста.
        /// </summary>
        [SetUp]
        public async Task Setup()
        {
            // New GUID ensures each test gets a completely separate InMemory database
            _options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _manager = new InventoryManager(_options);

            using (var seedContext = new AppDbContext(_options))
            {
                var category = new Category { Id = 1, Name = "Test Category" };
                seedContext.Categories.Add(category);

                seedContext.Products.Add(new Product
                {
                    Id = 1,
                    Article = "ART001",
                    Name = "Test Product",
                    ReorderLevel = 5,
                    CategoryId = 1
                });

                seedContext.Cells.Add(new WarehouseCell
                {
                    Id = 1,
                    Code = "A-01",
                    Capacity = 100
                });

                await seedContext.SaveChangesAsync();
            }
        }

        [TearDown]
        public void TearDown()
        {
            // InMemory база уничтожается автоматически при сборке мусора
        }

        #region Supply Tests

        [Test]
        public async Task CreateSupply_ShouldIncreaseStock()
        {
            await _manager.CreateSupplyAsync("SUP-001", "Supplier1",
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 100 } });

            int stock = await _manager.GetProductStockAsync(1, 1);
            Assert.That(stock, Is.EqualTo(10));
        }

        [Test]
        public async Task CreateSupply_ShouldRecordCorrectMovementType()
        {
            await _manager.CreateSupplyAsync("SUP-001", "Supplier1",
                new() { new() { ProductId = 1, CellId = 1, Quantity = 5, UnitCost = 50 } });

            using var context = new AppDbContext(_options);
            var movements = await context.Movements.ToListAsync();

            Assert.That(movements.Count, Is.EqualTo(1));
            Assert.That(movements[0].MovementType, Is.EqualTo("Supply"));
            Assert.That(movements[0].Quantity, Is.EqualTo(5));
        }

        #endregion

        #region Sale Tests

        [Test]
        public async Task CreateSale_ShouldReduceStock()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 100 } });

            await _manager.CreateSaleAsync("SALE-001", "Customer1",
                new() { new() { ProductId = 1, CellId = 1, Quantity = 3, SalePrice = 150 } });

            int stock = await _manager.GetProductStockAsync(1, 1);
            Assert.That(stock, Is.EqualTo(7));
        }

        [Test]
        public void CreateSale_WithInsufficientStock_ShouldThrow()
        {
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await _manager.CreateSupplyAsync("SUP-001", null,
                    new() { new() { ProductId = 1, CellId = 1, Quantity = 2, UnitCost = 100 } });

                await _manager.CreateSaleAsync("SALE-001", null,
                    new() { new() { ProductId = 1, CellId = 1, Quantity = 5, SalePrice = 150 } });
            });
        }

        #endregion

        #region Inventory Tests

        [Test]
        public async Task AdjustStock_WhenActualMatchesCurrent_ShouldNotCreateMovement()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 100 } });

            await _manager.AdjustStockAsync(1, 1, 10);

            using var context = new AppDbContext(_options);
            var adjustments = await context.Movements
                .Where(m => m.MovementType == "Adjustment")
                .ToListAsync();

            Assert.That(adjustments.Count, Is.EqualTo(0));
        }

        [Test]
        public async Task AdjustStock_WhenActualGreater_ShouldCreatePositiveAdjustment()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 5, UnitCost = 100 } });

            await _manager.AdjustStockAsync(1, 1, 8);

            int stock = await _manager.GetProductStockAsync(1, 1);
            Assert.That(stock, Is.EqualTo(8));

            using var context = new AppDbContext(_options);
            var adj = await context.Movements
                .FirstAsync(m => m.MovementType == "Adjustment");
            Assert.That(adj.Quantity, Is.EqualTo(3));
        }

        [Test]
        public async Task AdjustStock_WhenActualLess_ShouldCreateNegativeAdjustment()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 100 } });

            await _manager.AdjustStockAsync(1, 1, 7);

            int stock = await _manager.GetProductStockAsync(1, 1);
            Assert.That(stock, Is.EqualTo(7));

            using var context = new AppDbContext(_options);
            var adj = await context.Movements
                .FirstAsync(m => m.MovementType == "Adjustment");
            Assert.That(adj.Quantity, Is.EqualTo(-3));
        }

        #endregion

        #region Move Tests

        [Test]
        public async Task MoveProduct_ShouldTransferStockBetweenCells()
        {
            using var context = new AppDbContext(_options);
            context.Cells.Add(new WarehouseCell { Id = 2, Code = "B-01" });
            await context.SaveChangesAsync();

            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 100 } });

            await _manager.MoveProductAsync(1, 1, 2, 4);

            Assert.That(await _manager.GetProductStockAsync(1, 1), Is.EqualTo(6));
            Assert.That(await _manager.GetProductStockAsync(1, 2), Is.EqualTo(4));
        }

        [Test]
        public void MoveProduct_WithInsufficientSourceStock_ShouldThrow()
        {
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                using var context = new AppDbContext(_options);
                context.Cells.Add(new WarehouseCell { Id = 2, Code = "B-01" });
                await context.SaveChangesAsync();

                await _manager.CreateSupplyAsync("SUP-001", null,
                    new() { new() { ProductId = 1, CellId = 1, Quantity = 3, UnitCost = 100 } });

                await _manager.MoveProductAsync(1, 1, 2, 5);
            });
        }

        #endregion

        #region FIFO Tests

        [Test]
        public async Task CalculateFifoCost_SingleBatch_ReturnsUnitCost()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 50 } });

            decimal cost = await _manager.CalculateFifoCostAsync(1, 5);
            Assert.That(cost, Is.EqualTo(50m));
        }

        [Test]
        public async Task CalculateFifoCost_MultipleBatches_ReturnsWeightedAverage()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 5, UnitCost = 100 } });

            await _manager.CreateSupplyAsync("SUP-002", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 5, UnitCost = 200 } });

            decimal cost = await _manager.CalculateFifoCostAsync(1, 7);
            Assert.That(Math.Round(cost, 2), Is.EqualTo(128.57m));
        }

        [Test]
        public void CalculateFifoCost_WhenQuantityExceedsTotalSupply_ShouldThrow()
        {
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await _manager.CreateSupplyAsync("SUP-001", null,
                    new() { new() { ProductId = 1, CellId = 1, Quantity = 3, UnitCost = 100 } });

                await _manager.CalculateFifoCostAsync(1, 10);
            });
        }

        #endregion

        #region Critical Stock Tests

        [Test]
        public async Task GetCriticalStock_WhenStockBelowReorder_ReturnsProduct()
        {
            // Add stock via manager
            await _manager.CreateSupplyAsync(
                "SUP-TEST",
                null,
                new List<InventoryManager.SupplyItem>
                {
            new()
            {
                ProductId = 1,
                CellId = 1,
                Quantity = 3,
                UnitCost = 100
            }
                });

            // Direct database check
            using (var debugContext = new AppDbContext(_options))
            {
                // Check product
                var product = await debugContext.Products
                    .Include(p => p.Category)
                    .FirstOrDefaultAsync(p => p.Id == 1);
                TestContext.WriteLine($"Product found: {product != null}");
                TestContext.WriteLine($"Product Name: {product?.Name}");
                TestContext.WriteLine($"Product ReorderLevel: {product?.ReorderLevel}");

                // Check stock
                int stock = await debugContext.Movements
                    .Where(m => m.ProductId == 1)
                    .SumAsync(m => m.Quantity);
                TestContext.WriteLine($"Direct stock query: {stock}");

                // Check condition
                bool isCritical = stock < (product?.ReorderLevel ?? 0);
                TestContext.WriteLine($"Is critical? {stock} < {product?.ReorderLevel} = {isCritical}");

                // Check all movements
                var movements = await debugContext.Movements
                    .Where(m => m.ProductId == 1)
                    .ToListAsync();
                TestContext.WriteLine($"Movement count: {movements.Count}");
                foreach (var m in movements)
                {
                    TestContext.WriteLine($"  Movement: Id={m.Id}, Qty={m.Quantity}, Type={m.MovementType}, ProductId={m.ProductId}");
                }
            }

            // Now call the actual method
            var critical = (await _manager.GetCriticalStockAsync()).ToList();
            TestContext.WriteLine($"GetCriticalStockAsync returned: {critical.Count} items");

            // Also check GetTotalStockAsync
            int totalStock = await _manager.GetTotalStockAsync(1);
            TestContext.WriteLine($"GetTotalStockAsync: {totalStock}");

            Assert.That(critical.Count, Is.EqualTo(1),
                $"Expected 1 critical product. Stock={totalStock}, ReorderLevel=5");
        }

        [Test]
        public async Task GetCriticalStock_WhenStockEqualsReorder_NotCritical()
        {
            using var context = new AppDbContext(_options);
            context.Movements.Add(new ProductMovement
            {
                ProductId = 1,
                CellId = 1,
                Quantity = 5,
                MovementType = "Supply",
                UnitCost = 100,
                MovementDate = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            var critical = await _manager.GetCriticalStockAsync();
            Assert.That(critical.Any(), Is.False);
        }

        #endregion

        #region Return Tests

        [Test]
        public async Task ReturnProduct_ShouldIncreaseStock()
        {
            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 10, UnitCost = 100 } });

            await _manager.AdjustStockAsync(1, 1, 12, "Customer return");

            int stock = await _manager.GetProductStockAsync(1, 1);
            Assert.That(stock, Is.EqualTo(12));
        }

        #endregion

        #region Total Stock Tests

        [Test]
        public async Task GetTotalStock_ShouldSumAllCells()
        {
            using var context = new AppDbContext(_options);
            context.Cells.Add(new WarehouseCell { Id = 2, Code = "B-01" });
            await context.SaveChangesAsync();

            await _manager.CreateSupplyAsync("SUP-001", null,
                new() { new() { ProductId = 1, CellId = 1, Quantity = 5, UnitCost = 100 } });

            await _manager.CreateSupplyAsync("SUP-002", null,
                new() { new() { ProductId = 1, CellId = 2, Quantity = 5, UnitCost = 100 } });

            int total = await _manager.GetTotalStockAsync(1);
            Assert.That(total, Is.EqualTo(10));
        }

        #endregion
    }
}