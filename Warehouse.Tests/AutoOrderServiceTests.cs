using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Warehouse.Business;
using Warehouse.Data;
using Warehouse.Domain.Entities;

namespace Warehouse.Tests
{
    /// <summary>
    /// Модульные тесты для сервиса автоматического создания заказов поставщику.
    /// Проверяет все сценарии: выше/равно/ниже порога, неактивные правила,
    /// защиту от дубликатов, массовую проверку, управление правилами и историю.
    /// </summary>
    [TestFixture]
    public class AutoOrderServiceTests
    {
        private DbContextOptions<AppDbContext> _options = null!;
        private AutoOrderService _service = null!;
        private InventoryManager _inventoryManager = null!;

        /// <summary>
        /// Инициализация перед каждым тестом.
        /// Создаёт новый InMemory контекст, товар, ячейку и начальный остаток 10 ед.
        /// </summary>
        [SetUp]
        public async Task Setup()
        {
            _options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _inventoryManager = new InventoryManager(_options);
            _service = new AutoOrderService(_options);

            using (var seedContext = new AppDbContext(_options))
            {
                var category = new Category { Id = 1, Name = "Test Category" };
                seedContext.Categories.Add(category);

                seedContext.Products.Add(new Product
                {
                    Id = 1,
                    Article = "TEST-001",
                    Name = "Test Product",
                    ReorderLevel = 5,
                    CategoryId = 1
                });

                seedContext.Cells.Add(new WarehouseCell
                {
                    Id = 1,
                    Code = "C01",
                    Name = "Test Cell"
                });

                await seedContext.SaveChangesAsync();
            }

            // Начальный остаток: 10 единиц
            await _inventoryManager.CreateSupplyAsync(
                "SUP-INIT",
                null,
                new List<InventoryManager.SupplyItem>
                {
            new()
            {
                ProductId = 1,
                CellId = 1,
                Quantity = 10,
                UnitCost = 100
            }
                });
        }

        /// <summary>
        /// Очистка после каждого теста.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            // InMemory база данных уничтожается автоматически при сборке мусора
        }

        #region Основные тесты автозаказа

        /// <summary>
        /// Тест: остаток ВЫШЕ порога — заказ НЕ создаётся.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_StockAboveThreshold_ShouldNotCreateOrder()
        {
            // Arrange: порог = 5, текущий остаток = 10 (выше порога)
            await _service.SetReorderPointAsync(1, 5, 20);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Null,
                "Заказ не должен создаваться, если остаток выше порога.");
        }

        /// <summary>
        /// Тест: остаток РАВЕН порогу — заказ создаётся.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_StockEqualsThreshold_ShouldCreateOrder()
        {
            // Arrange: порог = 10, текущий остаток = 10 (равен порогу)
            await _service.SetReorderPointAsync(1, 10, 20);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Not.Null,
                "Заказ должен создаться, если остаток равен порогу.");
            Assert.That(result!.StockAtTrigger, Is.EqualTo(10));
            Assert.That(result.ThresholdAtTrigger, Is.EqualTo(10));
            Assert.That(result.OrderQuantity, Is.EqualTo(20));
            Assert.That(result.Status, Is.EqualTo("Created"));
        }

        /// <summary>
        /// Тест: остаток НИЖЕ порога — заказ создаётся.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_StockBelowThreshold_ShouldCreateOrder()
        {
            // Arrange: уменьшаем остаток до 3 (продаём 7)
            await _inventoryManager.CreateSaleAsync(
                "SALE-TEST",
                null,
                new List<InventoryManager.SaleItem>
                {
                    new()
                    {
                        ProductId = 1,
                        CellId = 1,
                        Quantity = 7,
                        SalePrice = 150
                    }
                });

            // Порог = 5, текущий остаток = 3
            await _service.SetReorderPointAsync(1, 5, 15);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Not.Null,
                "Заказ должен создаться, если остаток ниже порога.");
            Assert.That(result!.StockAtTrigger, Is.EqualTo(3));
            Assert.That(result.ThresholdAtTrigger, Is.EqualTo(5));
            Assert.That(result.OrderQuantity, Is.EqualTo(15));
            Assert.That(result.Status, Is.EqualTo("Created"));
        }

        /// <summary>
        /// Тест: нет правила точки заказа — заказ не создаётся.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_NoReorderPoint_ShouldReturnNull()
        {
            // Arrange: правило не задано

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Null,
                "Без правила автозаказ не должен создаваться.");
        }

        /// <summary>
        /// Тест: правило отключено — заказ не создаётся.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_InactiveRule_ShouldNotTrigger()
        {
            // Arrange: создаём и отключаем правило
            await _service.SetReorderPointAsync(1, 10, 20);
            await _service.DisableReorderPointAsync(1);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Null,
                "Отключенное правило не должно срабатывать.");
        }

        #endregion

        #region Тесты: после автозаказа остаток увеличивается

        /// <summary>
        /// Тест: после создания автозаказа остаток увеличивается,
        /// и повторный вызов не требуется.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_AfterSupply_StockIncreasesAndNoRepeatOrder()
        {
            // Arrange
            await _service.SetReorderPointAsync(1, 10, 20);

            int stockBefore = await _inventoryManager.GetTotalStockAsync(1);
            Assert.That(stockBefore, Is.EqualTo(10),
                "Начальный остаток должен быть 10.");

            // Act: первый вызов создаёт заказ и поставку
            var first = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(first, Is.Not.Null,
                "Первый вызов должен создать заказ.");
            Assert.That(first!.Status, Is.EqualTo("Created"));

            // Остаток увеличился: 10 + 20 = 30
            int stockAfter = await _inventoryManager.GetTotalStockAsync(1);
            Assert.That(stockAfter, Is.EqualTo(30),
                "После автозаказа остаток должен увеличиться на OrderQuantity.");

            // Второй вызов: остаток 30 > порог 10 — заказ не нужен
            var second = await _service.CheckAndCreateOrderAsync(1);
            Assert.That(second, Is.Null,
                "Остаток выше порога — повторный заказ не создаётся.");

            // Проверяем, что в базе только одна запись AutoOrder
            using var context = new AppDbContext(_options);
            var ordersCount = await context.AutoOrders.CountAsync();
            Assert.That(ordersCount, Is.EqualTo(1),
                "В базе должна быть только одна запись AutoOrder.");
        }

        #endregion

        #region Тесты защиты от дублирования

        /// <summary>
        /// Тест: если недавний заказ уже существует, повторный не создаётся,
        /// даже если остаток всё ещё ниже порога.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_RecentOrderExists_ShouldNotDuplicate()
        {
            // Arrange: создаём правило с порогом ВЫШЕ текущего остатка
            var reorderPoint = new ReorderPoint
            {
                ProductId = 1,
                ThresholdQuantity = 15,  // Порог выше остатка (10)
                OrderQuantity = 5,
                IsActive = true
            };

            using (var context = new AppDbContext(_options))
            {
                context.ReorderPoints.Add(reorderPoint);
                await context.SaveChangesAsync();
            }

            // Имитируем недавний заказ (создан 5 минут назад)
            using (var context = new AppDbContext(_options))
            {
                var recentOrder = new AutoOrder
                {
                    ProductId = 1,
                    ReorderPointId = reorderPoint.Id,
                    StockAtTrigger = 10,
                    ThresholdAtTrigger = 15,
                    OrderQuantity = 5,
                    Status = "Created",
                    CreatedAt = DateTime.UtcNow.AddMinutes(-5)
                };
                context.AutoOrders.Add(recentOrder);
                await context.SaveChangesAsync();
            }

            // Act: вызываем проверку — остаток (10) <= порог (15),
            // но заказ уже был 5 минут назад
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Null,
                "Не должен создаваться повторный заказ, если недавний уже существует.");
        }

        #endregion

        #region Тесты массовой проверки

        /// <summary>
        /// Тест: CheckAllProducts проверяет все товары с активными правилами.
        /// </summary>
        [Test]
        public async Task CheckAllProducts_ShouldCheckAllActiveProducts()
        {
            // Arrange: добавляем второй товар с остатком ниже порога
            using (var context = new AppDbContext(_options))
            {
                context.Products.Add(new Product
                {
                    Id = 2,
                    Article = "TEST-002",
                    Name = "Test Product 2",
                    ReorderLevel = 5
                });
                await context.SaveChangesAsync();
            }

            await _inventoryManager.CreateSupplyAsync(
                "SUP-INIT-2",
                null,
                new List<InventoryManager.SupplyItem>
                {
                    new()
                    {
                        ProductId = 2,
                        CellId = 1,
                        Quantity = 2,
                        UnitCost = 50
                    }
                });

            // Товар 1: остаток 10, порог 10 — должно сработать (остаток равен порогу)
            await _service.SetReorderPointAsync(1, 10, 20);
            // Товар 2: остаток 2, порог 5 — должно сработать (остаток ниже порога)
            await _service.SetReorderPointAsync(2, 5, 10);

            // Act
            var results = await _service.CheckAllProductsAsync();

            // Assert
            Assert.That(results, Is.Not.Empty,
                "CheckAllProducts должен вернуть результаты.");
            Assert.That(results.Count, Is.EqualTo(2),
                "Должны сработать оба товара.");
            Assert.That(results.Any(r => r.ProductId == 1), Is.True,
                "Должен сработать для товара 1 (остаток равен порогу).");
            Assert.That(results.Any(r => r.ProductId == 2), Is.True,
                "Должен сработать для товара 2 (остаток ниже порога).");
        }

        /// <summary>
        /// Тест: CheckAllProducts не проверяет товары без правил.
        /// </summary>
        [Test]
        public async Task CheckAllProducts_NoRules_ReturnsEmptyList()
        {
            // Arrange: правила не заданы

            // Act
            var results = await _service.CheckAllProductsAsync();

            // Assert
            Assert.That(results, Is.Empty,
                "Без правил CheckAllProducts должен вернуть пустой список.");
        }

        #endregion

        #region Тесты управления правилами

        /// <summary>
        /// Тест: создание нового правила точки заказа.
        /// </summary>
        [Test]
        public async Task SetReorderPoint_NewProduct_CreatesRule()
        {
            // Act
            var rule = await _service.SetReorderPointAsync(1, 10, 25);

            // Assert
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule.ProductId, Is.EqualTo(1));
            Assert.That(rule.ThresholdQuantity, Is.EqualTo(10));
            Assert.That(rule.OrderQuantity, Is.EqualTo(25));
            Assert.That(rule.IsActive, Is.True);
        }

        /// <summary>
        /// Тест: обновление существующего правила точки заказа.
        /// </summary>
        [Test]
        public async Task SetReorderPoint_ExistingProduct_UpdatesRule()
        {
            // Arrange: создаём правило
            var first = await _service.SetReorderPointAsync(1, 5, 15);
            Assert.That(first.ThresholdQuantity, Is.EqualTo(5));
            Assert.That(first.OrderQuantity, Is.EqualTo(15));

            // Act: обновляем порог и количество заказа
            var updated = await _service.SetReorderPointAsync(1, 8, 30);

            // Assert
            Assert.That(updated.ThresholdQuantity, Is.EqualTo(8),
                "Порог должен обновиться.");
            Assert.That(updated.OrderQuantity, Is.EqualTo(30),
                "Количество заказа должно обновиться.");
            Assert.That(updated.IsActive, Is.True,
                "Правило должно остаться активным.");

            // Проверяем, что в базе только одно правило
            using var context = new AppDbContext(_options);
            var count = await context.ReorderPoints.CountAsync(r => r.ProductId == 1);
            Assert.That(count, Is.EqualTo(1),
                "Должно быть только одно правило для товара.");
        }

        /// <summary>
        /// Тест: отключение правила точки заказа.
        /// </summary>
        [Test]
        public async Task DisableReorderPoint_ShouldSetInactive()
        {
            // Arrange
            await _service.SetReorderPointAsync(1, 5, 15);

            // Act
            await _service.DisableReorderPointAsync(1);

            // Assert: после отключения правило не должно срабатывать
            var result = await _service.CheckAndCreateOrderAsync(1);
            Assert.That(result, Is.Null,
                "После отключения правило не должно срабатывать.");

            // Проверяем в базе
            using var context = new AppDbContext(_options);
            var rule = await context.ReorderPoints
                .FirstOrDefaultAsync(r => r.ProductId == 1);
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule!.IsActive, Is.False,
                "Правило должно быть неактивным.");
        }

        /// <summary>
        /// Тест: отключение несуществующего правила не вызывает ошибок.
        /// </summary>
        [Test]
        public async Task DisableReorderPoint_NoRule_DoesNotThrow()
        {
            // Act & Assert: не должно выбрасывать исключение
            Assert.DoesNotThrowAsync(async () =>
                await _service.DisableReorderPointAsync(999));
        }

        #endregion

        #region Тесты истории заказов

        /// <summary>
        /// Тест: получение истории автоматических заказов по товару.
        /// </summary>
        [Test]
        public async Task GetAutoOrderHistory_ShouldReturnOrders()
        {
            // Arrange: создаём правило и вызываем срабатывание
            await _service.SetReorderPointAsync(1, 10, 20);
            await _service.CheckAndCreateOrderAsync(1);

            // Act
            var history = await _service.GetAutoOrderHistoryAsync(1);

            // Assert
            Assert.That(history, Is.Not.Empty,
                "История должна содержать записи.");
            Assert.That(history.Count, Is.EqualTo(1),
                "Должна быть одна запись.");
            Assert.That(history[0].ProductId, Is.EqualTo(1));
            Assert.That(history[0].Status, Is.EqualTo("Created"));
            Assert.That(history[0].OrderQuantity, Is.EqualTo(20));
        }

        /// <summary>
        /// Тест: получение истории без фильтра по товару возвращает все записи.
        /// </summary>
        [Test]
        public async Task GetAutoOrderHistory_NoFilter_ReturnsAllOrders()
        {
            // Arrange: добавляем второй товар и два правила
            using (var context = new AppDbContext(_options))
            {
                context.Products.Add(new Product
                {
                    Id = 2,
                    Article = "TEST-002",
                    Name = "Test Product 2",
                    ReorderLevel = 5
                });
                await context.SaveChangesAsync();
            }

            await _inventoryManager.CreateSupplyAsync(
                "SUP-INIT-2",
                null,
                new List<InventoryManager.SupplyItem>
                {
                    new()
                    {
                        ProductId = 2,
                        CellId = 1,
                        Quantity = 5,
                        UnitCost = 50
                    }
                });

            await _service.SetReorderPointAsync(1, 10, 20);
            await _service.SetReorderPointAsync(2, 5, 10);

            // Вызываем срабатывание для обоих
            await _service.CheckAndCreateOrderAsync(1);
            await _service.CheckAndCreateOrderAsync(2);

            // Act
            var history = await _service.GetAutoOrderHistoryAsync();

            // Assert
            Assert.That(history, Is.Not.Empty,
                "История должна содержать записи.");
            Assert.That(history.Count, Is.GreaterThanOrEqualTo(2),
                "Должно быть не менее двух записей.");
            Assert.That(history.All(a => a.Status == "Created"), Is.True,
                "Все записи должны иметь статус Created.");
        }

        /// <summary>
        /// Тест: история для товара без заказов возвращает пустой список.
        /// </summary>
        [Test]
        public async Task GetAutoOrderHistory_NoOrders_ReturnsEmptyList()
        {
            // Act
            var history = await _service.GetAutoOrderHistoryAsync(1);

            // Assert
            Assert.That(history, Is.Empty,
                "Для товара без заказов история должна быть пустой.");
        }

        /// <summary>
        /// Тест: история с ограничением количества записей.
        /// </summary>
        [Test]
        public async Task GetAutoOrderHistory_MaxRecords_LimitsResults()
        {
            // Arrange: создаём правило, но не вызываем срабатывание
            await _service.SetReorderPointAsync(1, 10, 20);

            // Вручную добавляем 3 записи в историю
            using (var context = new AppDbContext(_options))
            {
                for (int i = 0; i < 3; i++)
                {
                    context.AutoOrders.Add(new AutoOrder
                    {
                        ProductId = 1,
                        StockAtTrigger = 10,
                        ThresholdAtTrigger = 10,
                        OrderQuantity = 20,
                        Status = "Created"
                    });
                }
                await context.SaveChangesAsync();
            }

            // Act: запрашиваем только 2 записи
            var history = await _service.GetAutoOrderHistoryAsync(1, maxRecords: 2);

            // Assert
            Assert.That(history.Count, Is.EqualTo(2),
                "Должно вернуться ровно 2 записи.");
        }

        #endregion

        #region Тесты граничных случаев
        /// <summary>
        /// Тест: нулевой порог срабатывает только когда остаток действительно равен 0.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_ZeroThreshold_WithStock_DoesNotTrigger()
        {
            // Arrange: порог = 0, остаток = 10 — НЕ должно сработать
            await _service.SetReorderPointAsync(1, 0, 5);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Null,
                "При остатке 10 и пороге 0 заказ не должен создаваться (10 > 0).");
        }

        /// <summary>
        /// Тест: нулевой остаток и нулевой порог — срабатывает.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_ZeroThreshold_ZeroStock_ShouldTrigger()
        {
            // Arrange: продаём весь остаток
            await _inventoryManager.CreateSaleAsync(
                "SALE-ALL",
                null,
                new List<InventoryManager.SaleItem>
                {
            new()
            {
                ProductId = 1,
                CellId = 1,
                Quantity = 10,
                SalePrice = 150
            }
                });

            // Порог = 0, остаток = 0
            await _service.SetReorderPointAsync(1, 0, 5);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Not.Null,
                "При остатке 0 и пороге 0 заказ должен создаваться (0 <= 0).");
            Assert.That(result!.StockAtTrigger, Is.EqualTo(0));
        }

        /// <summary>
        /// Тест: нулевой остаток — должен срабатывать.
        /// </summary>
        [Test]
        public async Task CheckAndCreateOrder_ZeroStock_ShouldTrigger()
        {
            // Arrange: продаём весь остаток
            await _inventoryManager.CreateSaleAsync(
                "SALE-ALL",
                null,
                new List<InventoryManager.SaleItem>
                {
                    new()
                    {
                        ProductId = 1,
                        CellId = 1,
                        Quantity = 10,
                        SalePrice = 150
                    }
                });

            await _service.SetReorderPointAsync(1, 5, 15);

            // Act
            var result = await _service.CheckAndCreateOrderAsync(1);

            // Assert
            Assert.That(result, Is.Not.Null,
                "При нулевом остатке заказ должен создаваться.");
            Assert.That(result!.StockAtTrigger, Is.EqualTo(0));
        }

        #endregion
    }
}