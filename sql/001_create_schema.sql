-- ============================================
-- Warehouse Management System
-- Database Creation Script
-- SQL Server
-- ============================================

-- Create Database (run separately if needed)
-- CREATE DATABASE WarehouseDB;
-- GO

USE [WarehouseDB];
GO

-- ============================================
-- 1. Categories Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Categories')
BEGIN
    CREATE TABLE Categories (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        CONSTRAINT UQ_Categories_Name UNIQUE (Name)
    );
    
    PRINT 'Table Categories created.';
END
GO

-- ============================================
-- 2. Products Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Products')
BEGIN
    CREATE TABLE Products (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Article NVARCHAR(50) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        Description NVARCHAR(1000) NULL,
        CategoryId INT NOT NULL,
        ReorderLevel INT NOT NULL DEFAULT 10,
        UnitOfMeasure NVARCHAR(20) NOT NULL DEFAULT N'шт',
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        
        CONSTRAINT UQ_Products_Article UNIQUE (Article),
        CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) 
            REFERENCES Categories(Id) 
            ON DELETE NO ACTION 
            ON UPDATE NO ACTION,
        CONSTRAINT CK_Products_ReorderLevel CHECK (ReorderLevel >= 0)
    );
    
    -- Index for faster search by article
    CREATE NONCLUSTERED INDEX IX_Products_Article 
        ON Products(Article);
    
    -- Index for filtering by category
    CREATE NONCLUSTERED INDEX IX_Products_CategoryId 
        ON Products(CategoryId);
    
    PRINT 'Table Products created.';
END
GO

-- ============================================
-- 3. Warehouse Cells Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'WarehouseCells')
BEGIN
    CREATE TABLE WarehouseCells (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Code NVARCHAR(20) NOT NULL,
        Name NVARCHAR(100) NULL,
        Capacity INT NOT NULL DEFAULT 1000,
        Location NVARCHAR(200) NULL,
        
        CONSTRAINT UQ_WarehouseCells_Code UNIQUE (Code),
        CONSTRAINT CK_WarehouseCells_Capacity CHECK (Capacity > 0)
    );
    
    CREATE NONCLUSTERED INDEX IX_WarehouseCells_Code 
        ON WarehouseCells(Code);
    
    PRINT 'Table WarehouseCells created.';
END
GO

-- ============================================
-- 4. Supplies Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Supplies')
BEGIN
    CREATE TABLE Supplies (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        SupplyNumber NVARCHAR(50) NOT NULL,
        SupplierName NVARCHAR(200) NULL,
        SupplyDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        TotalAmount DECIMAL(18,2) NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Created',
        Comment NVARCHAR(1000) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        
        CONSTRAINT UQ_Supplies_SupplyNumber UNIQUE (SupplyNumber),
        CONSTRAINT CK_Supplies_TotalAmount CHECK (TotalAmount IS NULL OR TotalAmount >= 0),
        CONSTRAINT CK_Supplies_Status CHECK (Status IN ('Created', 'InProgress', 'Completed', 'Cancelled'))
    );
    
    CREATE NONCLUSTERED INDEX IX_Supplies_SupplyNumber 
        ON Supplies(SupplyNumber);
    
    CREATE NONCLUSTERED INDEX IX_Supplies_SupplyDate 
        ON Supplies(SupplyDate);
    
    PRINT 'Table Supplies created.';
END
GO

-- ============================================
-- 5. Sales Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Sales')
BEGIN
    CREATE TABLE Sales (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        SaleNumber NVARCHAR(50) NOT NULL,
        CustomerName NVARCHAR(200) NULL,
        SaleDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        TotalAmount DECIMAL(18,2) NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Created',
        Comment NVARCHAR(1000) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        
        CONSTRAINT UQ_Sales_SaleNumber UNIQUE (SaleNumber),
        CONSTRAINT CK_Sales_TotalAmount CHECK (TotalAmount IS NULL OR TotalAmount >= 0),
        CONSTRAINT CK_Sales_Status CHECK (Status IN ('Created', 'InProgress', 'Completed', 'Cancelled'))
    );
    
    CREATE NONCLUSTERED INDEX IX_Sales_SaleNumber 
        ON Sales(SaleNumber);
    
    CREATE NONCLUSTERED INDEX IX_Sales_SaleDate 
        ON Sales(SaleDate);
    
    PRINT 'Table Sales created.';
END
GO

-- ============================================
-- 6. Product Movements Table
-- ============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ProductMovements')
BEGIN
    CREATE TABLE ProductMovements (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ProductId INT NOT NULL,
        CellId INT NOT NULL,
        SupplyId INT NULL,
        SaleId INT NULL,
        Quantity INT NOT NULL,
        MovementType NVARCHAR(20) NOT NULL,
        UnitCost DECIMAL(18,2) NULL,
        MovementDate DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        Comment NVARCHAR(500) NULL,
        
        CONSTRAINT FK_ProductMovements_Products FOREIGN KEY (ProductId) 
            REFERENCES Products(Id) 
            ON DELETE NO ACTION,
        CONSTRAINT FK_ProductMovements_WarehouseCells FOREIGN KEY (CellId) 
            REFERENCES WarehouseCells(Id) 
            ON DELETE NO ACTION,
        CONSTRAINT FK_ProductMovements_Supplies FOREIGN KEY (SupplyId) 
            REFERENCES Supplies(Id) 
            ON DELETE SET NULL,
        CONSTRAINT FK_ProductMovements_Sales FOREIGN KEY (SaleId) 
            REFERENCES Sales(Id) 
            ON DELETE SET NULL,
        CONSTRAINT CK_ProductMovements_MovementType 
            CHECK (MovementType IN ('Supply', 'Sale', 'Adjustment', 'Transfer')),
        CONSTRAINT CK_ProductMovements_UnitCost 
            CHECK (UnitCost IS NULL OR UnitCost >= 0)
    );
    
    -- Indexes for common queries
    CREATE NONCLUSTERED INDEX IX_ProductMovements_ProductId 
        ON ProductMovements(ProductId);
    
    CREATE NONCLUSTERED INDEX IX_ProductMovements_CellId 
        ON ProductMovements(CellId);
    
    CREATE NONCLUSTERED INDEX IX_ProductMovements_SupplyId 
        ON ProductMovements(SupplyId) 
        WHERE SupplyId IS NOT NULL;
    
    CREATE NONCLUSTERED INDEX IX_ProductMovements_SaleId 
        ON ProductMovements(SaleId) 
        WHERE SaleId IS NOT NULL;
    
    CREATE NONCLUSTERED INDEX IX_ProductMovements_MovementDate 
        ON ProductMovements(MovementDate);
    
    -- Composite index for stock calculation
    CREATE NONCLUSTERED INDEX IX_ProductMovements_ProductId_CellId 
        ON ProductMovements(ProductId, CellId);
    
    PRINT 'Table ProductMovements created.';
END
GO

-- ============================================
-- 7. View: Current Stock by Product and Cell
-- ============================================
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_CurrentStock')
    DROP VIEW vw_CurrentStock;
GO

CREATE VIEW vw_CurrentStock AS
SELECT 
    p.Id AS ProductId,
    p.Article,
    p.Name AS ProductName,
    c.Id AS CellId,
    c.Code AS CellCode,
    c.Name AS CellName,
    ISNULL(SUM(pm.Quantity), 0) AS CurrentStock,
    p.ReorderLevel,
    CASE 
        WHEN ISNULL(SUM(pm.Quantity), 0) = 0 THEN 'Out of Stock'
        WHEN ISNULL(SUM(pm.Quantity), 0) < p.ReorderLevel THEN 'Below Reorder Level'
        ELSE 'In Stock'
    END AS StockStatus
FROM 
    Products p
    CROSS JOIN WarehouseCells c
    LEFT JOIN ProductMovements pm ON pm.ProductId = p.Id AND pm.CellId = c.Id
GROUP BY 
    p.Id, p.Article, p.Name, c.Id, c.Code, c.Name, p.ReorderLevel;
GO

PRINT 'View vw_CurrentStock created.';
GO

-- ============================================
-- 8. View: Total Stock by Product (All Cells)
-- ============================================
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_TotalStock')
    DROP VIEW vw_TotalStock;
GO

CREATE VIEW vw_TotalStock AS
SELECT 
    p.Id AS ProductId,
    p.Article,
    p.Name AS ProductName,
    cat.Name AS CategoryName,
    ISNULL(SUM(pm.Quantity), 0) AS TotalStock,
    p.ReorderLevel,
    p.ReorderLevel - ISNULL(SUM(pm.Quantity), 0) AS Shortage,
    CASE 
        WHEN ISNULL(SUM(pm.Quantity), 0) = 0 THEN 'Out of Stock'
        WHEN ISNULL(SUM(pm.Quantity), 0) < p.ReorderLevel THEN 'Below Reorder Level'
        ELSE 'In Stock'
    END AS StockStatus
FROM 
    Products p
    LEFT JOIN Categories cat ON p.CategoryId = cat.Id
    LEFT JOIN ProductMovements pm ON pm.ProductId = p.Id
GROUP BY 
    p.Id, p.Article, p.Name, cat.Name, p.ReorderLevel;
GO

PRINT 'View vw_TotalStock created.';
GO

-- ============================================
-- 9. Stored Procedure: Get Critical Stock
-- ============================================
IF EXISTS (SELECT * FROM sys.procedures WHERE name = 'usp_GetCriticalStock')
    DROP PROCEDURE usp_GetCriticalStock;
GO

CREATE PROCEDURE usp_GetCriticalStock
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        ProductId,
        Article,
        ProductName,
        CategoryName,
        TotalStock,
        ReorderLevel,
        Shortage,
        StockStatus
    FROM 
        vw_TotalStock
    WHERE 
        TotalStock < ReorderLevel
    ORDER BY 
        Shortage DESC, ProductName ASC;
END
GO

PRINT 'Stored Procedure usp_GetCriticalStock created.';
GO

-- ============================================
-- 10. Stored Procedure: Get Movements History
-- ============================================
IF EXISTS (SELECT * FROM sys.procedures WHERE name = 'usp_GetMovementsHistory')
    DROP PROCEDURE usp_GetMovementsHistory;
GO

CREATE PROCEDURE usp_GetMovementsHistory
    @ProductId INT = NULL,
    @CellId INT = NULL,
    @StartDate DATETIME2 = NULL,
    @EndDate DATETIME2 = NULL,
    @MovementType NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        pm.Id,
        p.Article,
        p.Name AS ProductName,
        c.Code AS CellCode,
        pm.Quantity,
        pm.MovementType,
        pm.UnitCost,
        pm.MovementDate,
        pm.Comment,
        s.SupplyNumber,
        sl.SaleNumber
    FROM 
        ProductMovements pm
        INNER JOIN Products p ON pm.ProductId = p.Id
        INNER JOIN WarehouseCells c ON pm.CellId = c.Id
        LEFT JOIN Supplies s ON pm.SupplyId = s.Id
        LEFT JOIN Sales sl ON pm.SaleId = sl.Id
    WHERE 
        (@ProductId IS NULL OR pm.ProductId = @ProductId)
        AND (@CellId IS NULL OR pm.CellId = @CellId)
        AND (@StartDate IS NULL OR pm.MovementDate >= @StartDate)
        AND (@EndDate IS NULL OR pm.MovementDate <= @EndDate)
        AND (@MovementType IS NULL OR pm.MovementType = @MovementType)
    ORDER BY 
        pm.MovementDate DESC, pm.Id DESC;
END
GO

PRINT 'Stored Procedure usp_GetMovementsHistory created.';
GO

-- ============================================
-- Summary Output
-- ============================================
PRINT '============================================';
PRINT 'Database setup completed successfully!';
PRINT 'Tables created:';
PRINT '  - Categories';
PRINT '  - Products';
PRINT '  - WarehouseCells';
PRINT '  - Supplies';
PRINT '  - Sales';
PRINT '  - ProductMovements';
PRINT 'Views created:';
PRINT '  - vw_CurrentStock';
PRINT '  - vw_TotalStock';
PRINT 'Stored Procedures created:';
PRINT '  - usp_GetCriticalStock';
PRINT '  - usp_GetMovementsHistory';
PRINT '============================================';
GO