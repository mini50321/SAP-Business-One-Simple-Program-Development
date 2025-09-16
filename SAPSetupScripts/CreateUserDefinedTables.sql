-- =============================================
-- SAP Business One - QuePagar Integration Setup
-- Create User Defined Tables (UDTs)
-- =============================================

-- Create UDT for Affiliated Suppliers
IF NOT EXISTS (SELECT * FROM [dbo].[@AFFILIATEDSUPPLIERS] WHERE 1=0)
BEGIN
    CREATE TABLE [dbo].[@AFFILIATEDSUPPLIERS] (
        [Code] NVARCHAR(50) NOT NULL,
        [Name] NVARCHAR(100) NOT NULL,
        [U_CardCode] NVARCHAR(20) NOT NULL,
        [U_CardName] NVARCHAR(100) NOT NULL,
        [U_IsActive] CHAR(1) DEFAULT 'Y',
        [U_CreatedDate] DATETIME DEFAULT GETDATE(),
        [U_LastSyncDate] DATETIME NULL,
        [U_Notes] NVARCHAR(255) NULL,
        CONSTRAINT [PK_@AFFILIATEDSUPPLIERS] PRIMARY KEY ([Code])
    );
    
    PRINT 'Table @AFFILIATEDSUPPLIERS created successfully.';
END
ELSE
BEGIN
    PRINT 'Table @AFFILIATEDSUPPLIERS already exists.';
END

-- Create UDT for Integration Log
IF NOT EXISTS (SELECT * FROM [dbo].[@QUEPAGARLOG] WHERE 1=0)
BEGIN
    CREATE TABLE [dbo].[@QUEPAGARLOG] (
        [Code] NVARCHAR(50) NOT NULL,
        [Name] NVARCHAR(100) NOT NULL,
        [U_LogDate] DATETIME DEFAULT GETDATE(),
        [U_LogLevel] NVARCHAR(20) NOT NULL, -- INFO, WARNING, ERROR
        [U_Message] NVARCHAR(MAX) NOT NULL,
        [U_DocEntry] INT NULL,
        [U_DocNum] INT NULL,
        [U_SupplierCode] NVARCHAR(20) NULL,
        [U_IsSuccess] CHAR(1) DEFAULT 'N',
        [U_ResponseData] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_@QUEPAGARLOG] PRIMARY KEY ([Code])
    );
    
    PRINT 'Table @QUEPAGARLOG created successfully.';
END
ELSE
BEGIN
    PRINT 'Table @QUEPAGARLOG already exists.';
END

-- Create UDT for Integration Settings
IF NOT EXISTS (SELECT * FROM [dbo].[@QUEPAGARSETTINGS] WHERE 1=0)
BEGIN
    CREATE TABLE [dbo].[@QUEPAGARSETTINGS] (
        [Code] NVARCHAR(50) NOT NULL,
        [Name] NVARCHAR(100) NOT NULL,
        [U_SettingKey] NVARCHAR(100) NOT NULL,
        [U_SettingValue] NVARCHAR(MAX) NOT NULL,
        [U_SettingType] NVARCHAR(20) DEFAULT 'STRING', -- STRING, INT, BOOL, JSON
        [U_Description] NVARCHAR(255) NULL,
        [U_IsEncrypted] CHAR(1) DEFAULT 'N',
        [U_LastUpdated] DATETIME DEFAULT GETDATE(),
        CONSTRAINT [PK_@QUEPAGARSETTINGS] PRIMARY KEY ([Code])
    );
    
    -- Insert default settings
    INSERT INTO [dbo].[@QUEPAGARSETTINGS] ([Code], [Name], [U_SettingKey], [U_SettingValue], [U_SettingType], [U_Description])
    VALUES 
        ('SET001', 'API Key', 'QuePagarApiKey', '', 'STRING', 'QuePagar API Key for authentication'),
        ('SET002', 'API Base URL', 'QuePagarBaseUrl', 'https://quepagar.com/api/v1', 'STRING', 'QuePagar API base URL'),
        ('SET003', 'Sync Interval', 'SyncIntervalMinutes', '30', 'INT', 'Sync interval in minutes'),
        ('SET004', 'Token Expiration', 'TokenExpirationMinutes', '60', 'INT', 'JWT token expiration in minutes'),
        ('SET005', 'Enable Logging', 'EnableLogging', 'true', 'BOOL', 'Enable detailed logging'),
        ('SET006', 'Log Level', 'LogLevel', 'INFO', 'STRING', 'Logging level (DEBUG, INFO, WARNING, ERROR)');
    
    PRINT 'Table @QUEPAGARSETTINGS created successfully with default values.';
END
ELSE
BEGIN
    PRINT 'Table @QUEPAGARSETTINGS already exists.';
END

PRINT 'User Defined Tables setup completed successfully.';
