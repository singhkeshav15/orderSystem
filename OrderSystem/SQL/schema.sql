-- ============================================================
--  ADO.NET Order System — Database Schema
--  Compatible with: SQL Server 2019+ / SQL Server LocalDB
--
--  Run this script once to set up the database.
--  LocalDB connection string:
--    Server=(localdb)\MSSQLLocalDB;Database=OrderSystemDb;Trusted_Connection=True;
-- ============================================================

-- Create database (skip if already exists)
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'OrderSystemDb')
BEGIN
    CREATE DATABASE OrderSystemDb;
END
GO

USE OrderSystemDb;
GO

-- ── Products ───────────────────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Products' AND xtype='U')
BEGIN
    CREATE TABLE Products (
        ProductId   INT           IDENTITY(1,1) PRIMARY KEY,
        Name        NVARCHAR(150) NOT NULL,
        Price       DECIMAL(18,2) NOT NULL CHECK (Price >= 0)
    );
END
GO

-- ── Inventory ──────────────────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Inventory' AND xtype='U')
BEGIN
    CREATE TABLE Inventory (
        InventoryId       INT IDENTITY(1,1) PRIMARY KEY,
        ProductId         INT NOT NULL UNIQUE,
        QuantityAvailable INT NOT NULL DEFAULT 0 CHECK (QuantityAvailable >= 0),

        CONSTRAINT FK_Inventory_Products
            FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
    );
END
GO

-- ── Orders ─────────────────────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Orders' AND xtype='U')
BEGIN
    CREATE TABLE Orders (
        OrderId    INT           IDENTITY(1,1) PRIMARY KEY,
        CustomerId INT           NOT NULL,
        OrderType  NVARCHAR(50)  NOT NULL,   -- 'Regular Order' | 'Express Order' | 'Bulk Order'
        Status     NVARCHAR(20)  NOT NULL DEFAULT 'Pending',
        CreatedAt  DATETIME2     NOT NULL DEFAULT GETUTCDATE()
    );
END
GO

-- ── OrderItems ─────────────────────────────────────────────────────────────────
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='OrderItems' AND xtype='U')
BEGIN
    CREATE TABLE OrderItems (
        OrderItemId INT           IDENTITY(1,1) PRIMARY KEY,
        OrderId     INT           NOT NULL,
        ProductId   INT           NOT NULL,
        Quantity    INT           NOT NULL CHECK (Quantity > 0),
        UnitPrice   DECIMAL(18,2) NOT NULL CHECK (UnitPrice >= 0),

        CONSTRAINT FK_OrderItems_Orders
            FOREIGN KEY (OrderId) REFERENCES Orders(OrderId),

        CONSTRAINT FK_OrderItems_Products
            FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
    );
END
GO

-- ── Seed Data ──────────────────────────────────────────────────────────────────
-- Sample products (safe to run multiple times)
IF NOT EXISTS (SELECT 1 FROM Products)
BEGIN
    INSERT INTO Products (Name, Price) VALUES
        ('Laptop',     55000.00),
        ('Mouse',        799.00),
        ('Keyboard',    1499.00),
        ('Monitor',    18000.00),
        ('USB Hub',     1200.00);

    -- Seed matching inventory
    INSERT INTO Inventory (ProductId, QuantityAvailable)
    SELECT ProductId, 50
    FROM Products;

    PRINT 'Seed data inserted successfully.';
END
GO

-- ── Verification Query ─────────────────────────────────────────────────────────
SELECT 'Products'  AS TableName, COUNT(*) AS Rows FROM Products  UNION ALL
SELECT 'Inventory' AS TableName, COUNT(*) AS Rows FROM Inventory UNION ALL
SELECT 'Orders'    AS TableName, COUNT(*) AS Rows FROM Orders    UNION ALL
SELECT 'OrderItems'AS TableName, COUNT(*) AS Rows FROM OrderItems;
GO
