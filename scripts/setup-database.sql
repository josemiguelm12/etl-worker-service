-- =============================================
-- ETL Worker Service - Database Setup Script
-- Run this script to create the required tables
-- =============================================

-- Create database if it doesn't exist
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ETLDatabase')
BEGIN
    CREATE DATABASE ETLDatabase;
END
GO

USE ETLDatabase;
GO

-- =============================================
-- Table: Clientes (Customers)
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Clientes]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Clientes] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [Nombre] NVARCHAR(200) NOT NULL,
        [Email] NVARCHAR(200) NULL,
        [FechaRegistro] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [Origen] NVARCHAR(100) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE INDEX IX_Clientes_Email ON [dbo].[Clientes] ([Email]);
    CREATE INDEX IX_Clientes_Origen ON [dbo].[Clientes] ([Origen]);

    PRINT 'Table Clientes created successfully.';
END
ELSE
BEGIN
    PRINT 'Table Clientes already exists.';
END
GO

-- =============================================
-- Table: Productos (Products)
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Productos]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Productos] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [Nombre] NVARCHAR(200) NOT NULL,
        [Precio] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [Categoria] NVARCHAR(100) NULL,
        [FechaRegistro] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [Origen] NVARCHAR(100) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE INDEX IX_Productos_Categoria ON [dbo].[Productos] ([Categoria]);
    CREATE INDEX IX_Productos_Origen ON [dbo].[Productos] ([Origen]);

    PRINT 'Table Productos created successfully.';
END
ELSE
BEGIN
    PRINT 'Table Productos already exists.';
END
GO

-- =============================================
-- Table: Ventas (Sales)
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Ventas]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Ventas] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [Descripcion] NVARCHAR(500) NULL,
        [Total] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [Cantidad] INT NOT NULL DEFAULT 1,
        [FechaVenta] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [Origen] NVARCHAR(100) NOT NULL,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );

    CREATE INDEX IX_Ventas_FechaVenta ON [dbo].[Ventas] ([FechaVenta]);
    CREATE INDEX IX_Ventas_Origen ON [dbo].[Ventas] ([Origen]);

    PRINT 'Table Ventas created successfully.';
END
ELSE
BEGIN
    PRINT 'Table Ventas already exists.';
END
GO

-- =============================================
-- Table: ExtractedRecords (for DatabaseExtractor source)
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[ExtractedRecords]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[ExtractedRecords] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [CustomerName] NVARCHAR(200) NOT NULL,
        [Email] NVARCHAR(200) NULL,
        [OrderTotal] DECIMAL(18,2) NOT NULL DEFAULT 0,
        [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );

    -- Insert sample data for DatabaseExtractor
    INSERT INTO [dbo].[ExtractedRecords] ([CustomerName], [Email], [OrderTotal])
    VALUES 
        ('John Doe', 'john.doe@example.com', 150.00),
        ('Jane Smith', 'jane.smith@example.com', 275.50),
        ('Bob Johnson', 'bob.johnson@example.com', 89.99),
        ('Alice Brown', 'alice.brown@example.com', 199.99),
        ('Charlie Wilson', 'charlie.wilson@example.com', 350.00);

    PRINT 'Table ExtractedRecords created and populated with sample data.';
END
ELSE
BEGIN
    PRINT 'Table ExtractedRecords already exists.';
END
GO

PRINT '';
PRINT '=============================================';
PRINT 'ETL Database setup completed successfully!';
PRINT '=============================================';
