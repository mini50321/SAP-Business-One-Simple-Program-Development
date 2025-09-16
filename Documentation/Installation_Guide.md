# SAP QuePagar Integration - Installation Guide

## Prerequisites

Before installing the SAP QuePagar Integration, ensure you have the following:

### System Requirements
- **Operating System**: Windows Server 2016 or higher
- **SAP Business One**: Version 10.0 or higher
- **Database**: SQL Server 2016 or higher
- **.NET Runtime**: .NET 6.0 or higher
- **Memory**: Minimum 4GB RAM (8GB recommended)
- **Disk Space**: 500MB for application files

### Software Dependencies
- SAP Business One Data Interface (DI) API
- SAP Business One Service Layer (if using Service Layer features)
- QuePagar API access and credentials
- Visual Studio 2022 or .NET CLI (for building from source)

## Installation Steps

### Step 1: Prepare SAP Business One

1. **Install SAP Business One DI API**
   - Download and install the SAP Business One DI API from SAP
   - Ensure the DI API is properly registered on your system
   - Test the DI API connection to your SAP B1 database

2. **Create Database User**
   - Create a dedicated database user for the integration
   - Grant necessary permissions:
     ```sql
     -- Grant permissions to the integration user
     GRANT SELECT, INSERT, UPDATE ON [YOUR_DATABASE] TO [IntegrationUser]
     GRANT EXECUTE ON [YOUR_DATABASE] TO [IntegrationUser]
     ```

3. **Backup Database**
   - Create a full backup of your SAP B1 database before making changes
   - Store the backup in a secure location

### Step 2: Run SAP Setup Scripts

1. **Execute SQL Scripts**
   ```sql
   -- Run in your SAP B1 database
   -- 1. CreateUserDefinedTables.sql
   -- 2. CreateUserDefinedFields.sql
   ```

2. **Create User Defined Fields via DI API** (Alternative)
   - Use the provided `CreateUDFsViaDIAPI.cs` script
   - Run as a SAP B1 Add-on or through DI API

3. **Verify Setup**
   - Check that all tables and UDFs were created successfully
   - Verify data types and constraints are correct

### Step 3: Download and Build the Solution

1. **Download Source Code**
   ```bash
   # Clone or download the solution files
   git clone <repository-url>
   # Or extract from ZIP file
   ```

2. **Restore Dependencies**
   ```bash
   cd "SAP Business One Simple Program Development"
   dotnet restore
   ```

3. **Build Solution**
   ```bash
   # Build all projects
   dotnet build --configuration Release
   
   # Or build individual projects
   dotnet build SAPQuePagarService --configuration Release
   dotnet build SAPQuePagarWebAPI --configuration Release
   ```

### Step 4: Configure the Applications

#### Windows Service Configuration

1. **Edit Configuration File**
   ```json
   // SAPQuePagarService/appsettings.json
   {
     "IntegrationConfig": {
       "QuePagarApiKey": "YOUR_QUEPAGAR_API_KEY",
       "QuePagarBaseUrl": "https://quepagar.com/api/v1",
       "SAPServer": "YOUR_SAP_SERVER",
       "SAPDatabase": "YOUR_SAP_DATABASE",
       "SAPUsername": "YOUR_SAP_USERNAME",
       "SAPPassword": "YOUR_SAP_PASSWORD",
       "SyncIntervalMinutes": 30,
       "JwtSecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS",
       "EnableLogging": true,
       "LogFilePath": "C:\\Logs\\SAPQuePagarIntegration"
     }
   }
   ```

2. **Create Log Directory**
   ```cmd
   mkdir C:\Logs\SAPQuePagarIntegration
   ```

#### Web API Configuration

1. **Edit Configuration File**
   ```json
   // SAPQuePagarWebAPI/appsettings.json
   {
     "IntegrationConfig": {
       "QuePagarApiKey": "YOUR_QUEPAGAR_API_KEY",
       "QuePagarBaseUrl": "https://quepagar.com/api/v1",
       "SAPServer": "YOUR_SAP_SERVER",
       "SAPDatabase": "YOUR_SAP_DATABASE",
       "SAPUsername": "YOUR_SAP_USERNAME",
       "SAPPassword": "YOUR_SAP_PASSWORD",
       "JwtSecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS"
     },
     "JwtSettings": {
       "SecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS",
       "Issuer": "SAPQuePagarIntegration",
       "Audience": "QuePagarAPI",
       "ExpirationMinutes": 60
     }
   }
   ```

### Step 5: Install Windows Service

1. **Publish the Service**
   ```bash
   dotnet publish SAPQuePagarService -c Release -o C:\SAPQuePagar\Service
   ```

2. **Install as Windows Service**
   ```cmd
   # Using sc command
   sc create "SAPQuePagarIntegration" binPath="C:\SAPQuePagar\Service\SAPQuePagarService.exe" start=auto
   
   # Or using PowerShell
   New-Service -Name "SAPQuePagarIntegration" -BinaryPathName "C:\SAPQuePagar\Service\SAPQuePagarService.exe" -StartupType Automatic
   ```

3. **Start the Service**
   ```cmd
   sc start "SAPQuePagarIntegration"
   
   # Or using PowerShell
   Start-Service -Name "SAPQuePagarIntegration"
   ```

4. **Verify Service Status**
   ```cmd
   sc query "SAPQuePagarIntegration"
   
   # Or using PowerShell
   Get-Service -Name "SAPQuePagarIntegration"
   ```

### Step 6: Deploy Web API

1. **Publish the Web API**
   ```bash
   dotnet publish SAPQuePagarWebAPI -c Release -o C:\SAPQuePagar\WebAPI
   ```

2. **Configure IIS** (Optional)
   - Create a new application pool for .NET 6.0
   - Create a new website pointing to the published folder
   - Configure SSL certificate if needed

3. **Run as Console Application** (Alternative)
   ```bash
   cd C:\SAPQuePagar\WebAPI
   dotnet SAPQuePagarWebAPI.dll
   ```

### Step 7: Configure Affiliated Suppliers

1. **Add Suppliers to Custom Table**
   ```sql
   INSERT INTO [@AFFILIATEDSUPPLIERS] 
   (Code, Name, U_CardCode, U_CardName, U_IsActive, U_CreatedDate)
   VALUES 
   ('SUP001', 'Supplier 1', 'S00001', 'ABC Supplier', 'Y', GETDATE()),
   ('SUP002', 'Supplier 2', 'S00002', 'XYZ Supplier', 'Y', GETDATE());
   ```

2. **Mark Business Partners as Affiliated**
   - Open SAP Business One
   - Go to Business Partners
   - Edit each supplier
   - Set `U_IsAffiliated` field to "Y"
   - Save the changes

### Step 8: Test the Installation

1. **Test Windows Service**
   ```cmd
   # Check service status
   sc query "SAPQuePagarIntegration"
   
   # Check logs
   type C:\Logs\SAPQuePagarIntegration\SAPQuePagarService.log
   ```

2. **Test Web API**
   ```bash
   # Test health endpoint
   curl https://your-api-url/health
   
   # Test authentication
   curl -X POST "https://your-api-url/api/auth/token" \
     -H "Content-Type: application/json" \
     -d '{"username": "your_username", "password": "your_password"}'
   ```

3. **Test Integration**
   - Create a test invoice for an affiliated supplier
   - Wait for the sync interval
   - Check logs for sync activity
   - Verify data in QuePagar (if available)

## Post-Installation Configuration

### Configure Sync Settings

1. **Update Sync Interval**
   ```sql
   UPDATE [@QUEPAGARSETTINGS] 
   SET U_SettingValue = '15' 
   WHERE U_SettingKey = 'SyncIntervalMinutes'
   ```

2. **Enable/Disable Logging**
   ```sql
   UPDATE [@QUEPAGARSETTINGS] 
   SET U_SettingValue = 'true' 
   WHERE U_SettingKey = 'EnableLogging'
   ```

### Configure Monitoring

1. **Set up Log Monitoring**
   - Configure log rotation
   - Set up alerts for errors
   - Monitor disk space

2. **Set up Performance Monitoring**
   - Monitor service performance
   - Track sync success rates
   - Monitor API response times

## Troubleshooting

### Common Installation Issues

1. **Service Won't Start**
   - Check configuration files
   - Verify .NET 6.0 is installed
   - Check Windows Event Log
   - Verify SAP connection credentials

2. **SAP Connection Failed**
   - Verify SAP server is accessible
   - Check database credentials
   - Ensure DI API is properly installed
   - Test connection manually

3. **QuePagar API Errors**
   - Verify API key is correct
   - Check network connectivity
   - Review API documentation
   - Test API endpoints manually

4. **Permission Issues**
   - Run as administrator during installation
   - Check file permissions
   - Verify database user permissions
   - Check Windows service account

### Log Analysis

1. **Service Logs**
   - Location: `C:\Logs\SAPQuePagarIntegration\`
   - Files: `SAPQuePagarService.log`, `Integration.log`
   - Level: INFO, WARNING, ERROR

2. **Windows Event Log**
   - Source: `SAPQuePagarIntegration`
   - Log: `Application`
   - Level: Information, Warning, Error

3. **Web API Logs**
   - Location: `C:\Logs\SAPQuePagarIntegration\`
   - Files: `SAPQuePagarWebAPI.log`
   - Level: DEBUG, INFO, WARNING, ERROR

## Uninstallation

### Remove Windows Service
```cmd
sc stop "SAPQuePagarIntegration"
sc delete "SAPQuePagarIntegration"
```

### Remove Files
```cmd
rmdir /s C:\SAPQuePagar
rmdir /s C:\Logs\SAPQuePagarIntegration
```

### Remove Database Objects (Optional)
```sql
-- Only if you want to completely remove the integration
DROP TABLE [@AFFILIATEDSUPPLIERS]
DROP TABLE [@QUEPAGARLOG]
DROP TABLE [@QUEPAGARSETTINGS]

-- Remove UDFs (requires DI API or manual removal)
-- This should be done through SAP B1 UI or DI API
```

## Support

For installation support:

1. Check the troubleshooting section
2. Review log files
3. Contact the development team
4. Submit issues via the project repository

## Security Considerations

1. **Credentials**
   - Store credentials securely
   - Use encrypted configuration files
   - Rotate passwords regularly

2. **Network Security**
   - Use HTTPS for API communication
   - Configure firewall rules
   - Implement network segmentation

3. **Access Control**
   - Limit service account permissions
   - Use principle of least privilege
   - Monitor access logs

4. **Data Protection**
   - Encrypt sensitive data
   - Implement data retention policies
   - Regular security audits
