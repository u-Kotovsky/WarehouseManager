-- ============================================
-- Warehouse Management Test Data Script
-- Database: WarehouseDB
-- ============================================

USE [WarehouseDB];
GO

-- 1. Insert Categories
INSERT INTO Categories (Name, Description) VALUES
('Электроника', 'Бытовая и компьютерная техника'),
('Одежда', 'Мужская и женская одежда'),
('Продукты', 'Бакалея и напитки'),
('Канцтовары', 'Офисные принадлежности');

-- 2. Insert Products
INSERT INTO Products (Article, Name, Description, CategoryId, ReorderLevel, UnitOfMeasure) VALUES
('EL-001', 'Ноутбук ASUS Vivobook', '15.6" IPS, Ryzen 5', 1, 5, 'шт'),
('EL-002', 'Смартфон Samsung Galaxy A54', '6.4" AMOLED, 128GB', 1, 10, 'шт'),
('CL-001', 'Куртка мужская зимняя', 'Размеры S-XXL', 2, 20, 'шт'),
('CL-002', 'Джинсы женские', 'Синие, размер 42-48', 2, 30, 'шт'),
('FD-001', 'Макароны твердых сортов', '500 г', 3, 100, 'уп'),
('FD-002', 'Чай черный Greenfield', '100 пакетиков', 3, 50, 'уп'),
('OF-001', 'Бумага офисная A4', '500 листов, 80 г/м2', 4, 200, 'пач'),
('OF-002', 'Ручка шариковая синяя', 'Набор 10 шт', 4, 150, 'наб');

-- 3. Insert Warehouse Cells
INSERT INTO WarehouseCells (Code, Name, Capacity, Location) VALUES
('A-01', 'Стеллаж A, полка 1', 200, 'Зона А'),
('A-02', 'Стеллаж A, полка 2', 150, 'Зона А'),
('B-01', 'Стеллаж B, нижняя полка', 300, 'Зона B'),
('B-02', 'Стеллаж B, верхняя полка', 250, 'Зона B');

-- 4. Insert Supplies
INSERT INTO Supplies (SupplyNumber, SupplierName, SupplyDate, TotalAmount, Status, Comment) VALUES
('SUP-20250101', 'ООО ТехноМаркет', '2025-01-15 10:30:00', 350000.00, 'Completed', 'Квартальная поставка электроники'),
('SUP-20250102', 'ИП Иванов А.А.', '2025-02-20 14:00:00', 120000.00, 'Completed', 'Поставка одежды'),
('SUP-20250103', 'ООО ПродуктОпт', '2025-03-05 09:15:00', 45000.00, 'Completed', 'Бакалея'),
('SUP-20250104', 'Канцлер-М', '2025-04-01 11:00:00', 25000.00, 'Completed', 'Офисные товары');

-- 5. Insert Sales
INSERT INTO Sales (SaleNumber, CustomerName, SaleDate, TotalAmount, Status, Comment) VALUES
('SALE-20250101', 'Розничный магазин "Электроник"', '2025-01-20 16:00:00', 280000.00, 'Completed', 'Оптовая продажа'),
('SALE-20250102', 'ИП Петров', '2025-02-25 12:30:00', 150000.00, 'Completed', 'Одежда для перепродажи'),
('SALE-20250103', 'ООО Столовая №5', '2025-03-10 10:00:00', 35000.00, 'Completed', 'Продукты для общепита'),
('SALE-20250104', 'ООО БизнесЛайн', '2025-04-05 15:45:00', 18000.00, 'Completed', 'Канцтовары для офиса');

-- 6. Insert Product Movements
-- Movement types: Supply, Sale, Adjustment, Transfer

-- Supply movements (from SUP-20250101: EL-001, EL-002)
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(1, 1, 1, NULL, 10, 'Supply', 35000.00, '2025-01-15 10:30:00', 'Ноутбуки на стеллаж A-01'),
(2, 1, 1, NULL, 20, 'Supply', 7500.00, '2025-01-15 10:30:00', 'Смартфоны на стеллаж A-01');

-- Supply movements (from SUP-20250102: CL-001, CL-002)
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(3, 2, 2, NULL, 50, 'Supply', 2000.00, '2025-02-20 14:00:00', 'Куртки на A-02'),
(4, 2, 2, NULL, 80, 'Supply', 800.00, '2025-02-20 14:00:00', 'Джинсы на A-02');

-- Supply movements (from SUP-20250103: FD-001, FD-002)
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(5, 3, 3, NULL, 200, 'Supply', 50.00, '2025-03-05 09:15:00', 'Макароны на B-01'),
(6, 3, 3, NULL, 150, 'Supply', 120.00, '2025-03-05 09:15:00', 'Чай на B-01');

-- Supply movements (from SUP-20250104: OF-001, OF-002)
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(7, 4, 4, NULL, 500, 'Supply', 150.00, '2025-04-01 11:00:00', 'Бумага на B-02'),
(8, 4, 4, NULL, 300, 'Supply', 30.00, '2025-04-01 11:00:00', 'Ручки на B-02');

-- Sale movements (reduce stock)
-- SALE-20250101: sold 5 laptops, 10 smartphones
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(1, 1, NULL, 1, -5, 'Sale', 35000.00, '2025-01-20 16:00:00', 'Продажа ноутбуков'),
(2, 1, NULL, 1, -10, 'Sale', 7500.00, '2025-01-20 16:00:00', 'Продажа смартфонов');

-- SALE-20250102: sold 20 jackets, 30 jeans
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(3, 2, NULL, 2, -20, 'Sale', 2000.00, '2025-02-25 12:30:00', 'Продажа курток'),
(4, 2, NULL, 2, -30, 'Sale', 800.00, '2025-02-25 12:30:00', 'Продажа джинсов');

-- SALE-20250103: sold 100 macaroni, 50 tea
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(5, 3, NULL, 3, -100, 'Sale', 50.00, '2025-03-10 10:00:00', 'Продажа макарон'),
(6, 3, NULL, 3, -50, 'Sale', 120.00, '2025-03-10 10:00:00', 'Продажа чая');

-- SALE-20250104: sold 200 paper, 100 pens
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(7, 4, NULL, 4, -200, 'Sale', 150.00, '2025-04-05 15:45:00', 'Продажа бумаги'),
(8, 4, NULL, 4, -100, 'Sale', 30.00, '2025-04-05 15:45:00', 'Продажа ручек');

-- Adjustment movements (inventory corrections)
-- Found 2 extra laptops during inventory (surplus)
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(1, 1, NULL, NULL, 2, 'Adjustment', NULL, '2025-02-01 08:00:00', 'Излишек при инвентаризации');

-- Found 5 macaroni packs damaged (shortage)
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(5, 3, NULL, NULL, -5, 'Adjustment', NULL, '2025-03-15 13:00:00', 'Порча товара');

-- Transfer movement: move 10 smartphones from A-01 to B-01
INSERT INTO ProductMovements (ProductId, CellId, SupplyId, SaleId, Quantity, MovementType, UnitCost, MovementDate, Comment)
VALUES
(2, 1, NULL, NULL, -10, 'Transfer', NULL, '2025-02-10 11:30:00', 'Перемещение на B-01'),
(2, 3, NULL, NULL, 10, 'Transfer', NULL, '2025-02-10 11:30:00', 'Перемещение с A-01');

-- ============================================
-- 7. Insert Reorder Points (auto-order rules)
-- ============================================
INSERT INTO ReorderPoints (ProductId, ThresholdQuantity, OrderQuantity, IsActive) VALUES
(1, 5, 10, 1),    -- Ноутбук: заказывать 10 шт., когда остаток <= 5
(5, 100, 200, 1), -- Макароны: заказывать 200 уп., когда остаток <= 100
(7, 300, 500, 1); -- Бумага: заказывать 500 пач., когда остаток <= 300

-- ============================================
-- 8. Insert Auto Orders (history of automatic orders)
-- ============================================

-- Create a supply that was generated by an auto-order for product 1
INSERT INTO Supplies (SupplyNumber, SupplierName, SupplyDate, TotalAmount, Status, Comment) VALUES
('AUTO-20250301', 'Автоматический заказ', '2025-03-01 08:00:00', 350000.00, 'Completed', 'Автозаказ: остаток ноутбуков ниже порога');
-- This supply gets ID = 5

-- Insert the auto-order record referencing that supply
INSERT INTO AutoOrders (ProductId, ReorderPointId, SupplyId, StockAtTrigger, ThresholdAtTrigger, OrderQuantity, Status, CreatedAt) VALUES
(1, 1, 5, 3, 5, 10, 'Created', '2025-03-01 08:00:00');

-- Another auto-order for product 5 that failed
INSERT INTO AutoOrders (ProductId, ReorderPointId, SupplyId, StockAtTrigger, ThresholdAtTrigger, OrderQuantity, Status, ErrorMessage, CreatedAt) VALUES
(5, 2, NULL, 95, 100, 200, 'Failed', 'Недостаточно средств на счёте', '2025-03-15 09:00:00');