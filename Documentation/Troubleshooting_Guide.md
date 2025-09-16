# SAP QuePagar Integration - Troubleshooting Guide

## Common Issues and Solutions

### 1. Service Won't Start

#### Symptoms
- Windows Service fails to start
- Service status shows "Stopped" or "Error"
- Event Viewer shows service startup errors

#### Possible Causes
- Configuration file errors
- Missing dependencies
- Permission issues
- Invalid credentials

#### Solutions

1. **Check Configuration Files**
   ```cmd
   # Validate JSON syntax
   type SAPQuePagarService\appsettings.json | findstr /C:"{"
   ```

2. **Verify Dependencies**
   ```cmd
   # Check .NET 6.0 installation
   dotnet --version
   
   # Check SAP DI API installation
   reg query "HKEY_LOCAL_MACHINE\SOFTWARE\SAP Business One\DI API"
   ```

3. **Check Permissions**
   ```cmd
   # Run as administrator
   sc config "SAPQuePagarIntegration" obj= "LocalSystem"
   ```

4. **Review Event Logs**
   ```cmd
   # Check Windows Event Log
   eventvwr.msc
   # Look for source: "SAPQuePagarIntegration"
   ```

### 2. SAP Connection Failed

#### Symptoms
- Service starts but can't connect to SAP
- Logs show "Failed to connect to SAP Business One"
- Authentication errors

#### Possible Causes
- Incorrect server credentials
- SAP server not accessible
- DI API not properly installed
- Database connection issues

#### Solutions

1. **Verify SAP Credentials**
   ```json
   {
     "IntegrationConfig": {
       "SAPServer": "YOUR_SERVER_IP_OR_NAME",
       "SAPDatabase": "YOUR_DATABASE_NAME",
       "SAPUsername": "YOUR_USERNAME",
       "SAPPassword": "YOUR_PASSWORD"
     }
   }
   ```

2. **Test SAP Connection Manually**
   ```csharp
   // Test connection using DI API
   Company company = new Company();
   company.Server = "YOUR_SERVER";
   company.DbServerType = BoDataServerTypes.dst_MSSQL2019;
   company.CompanyDB = "YOUR_DATABASE";
   company.UserName = "YOUR_USERNAME";
   company.Password = "YOUR_PASSWORD";
   
   int result = company.Connect();
   if (result == 0)
   {
       Console.WriteLine("SAP connection successful");
   }
   else
   {
       Console.WriteLine("SAP connection failed: " + company.GetLastErrorDescription());
   }
   ```

3. **Check Network Connectivity**
   ```cmd
   # Test network connectivity
   ping YOUR_SAP_SERVER
   telnet YOUR_SAP_SERVER 1433
   ```

4. **Verify DI API Installation**
   ```cmd
   # Check DI API registration
   reg query "HKEY_LOCAL_MACHINE\SOFTWARE\SAP Business One\DI API"
   
   # Check DI API files
   dir "C:\Program Files (x86)\SAP\SAP Business One\DI API"
   ```

### 3. QuePagar API Errors

#### Symptoms
- Service connects to SAP but fails to send data
- Logs show "Failed to connect to QuePagar API"
- HTTP errors (401, 403, 500)

#### Possible Causes
- Invalid API key
- Network connectivity issues
- API rate limiting
- Invalid data format

#### Solutions

1. **Verify API Key**
   ```json
   {
     "IntegrationConfig": {
       "QuePagarApiKey": "YOUR_VALID_API_KEY",
       "QuePagarBaseUrl": "https://quepagar.com/api/v1"
     }
   }
   ```

2. **Test API Connection**
   ```bash
   # Test API endpoint
   curl -X GET "https://quepagar.com/api/v1/token?APIKEY=YOUR_API_KEY"
   ```

3. **Check Network Connectivity**
   ```cmd
   # Test HTTPS connectivity
   telnet quepagar.com 443
   
   # Test DNS resolution
   nslookup quepagar.com
   ```

4. **Review API Rate Limits**
   ```json
   {
     "RateLimiting": {
       "EnableRateLimiting": true,
       "RequestsPerMinute": 50,
       "BurstLimit": 10
     }
   }
   ```

### 4. Documents Not Syncing

#### Symptoms
- Service runs but no documents are processed
- Logs show "No documents found for synchronization"
- Documents remain in pending status

#### Possible Causes
- No affiliated suppliers configured
- Documents not in correct status
- UDF values not set correctly
- Date filtering issues

#### Solutions

1. **Check Affiliated Suppliers**
   ```sql
   -- Verify affiliated suppliers
   SELECT * FROM [@AFFILIATEDSUPPLIERS] WHERE U_IsActive = 'Y'
   
   -- Check business partner UDF
   SELECT CardCode, CardName, U_IsAffiliated 
   FROM OCRD 
   WHERE U_IsAffiliated = 'Y'
   ```

2. **Verify Document Status**
   ```sql
   -- Check invoice status
   SELECT DocEntry, DocNum, DocStatus, U_QuePagarLastSent, UpdateDate
   FROM OINV 
   WHERE CardCode IN (SELECT U_CardCode FROM [@AFFILIATEDSUPPLIERS] WHERE U_IsActive = 'Y')
   
   -- Check credit note status
   SELECT DocEntry, DocNum, DocStatus, U_QuePagarLastSent, UpdateDate
   FROM ORIN 
   WHERE CardCode IN (SELECT U_CardCode FROM [@AFFILIATEDSUPPLIERS] WHERE U_IsActive = 'Y')
   ```

3. **Reset UDF Values**
   ```sql
   -- Reset last sent timestamps
   UPDATE OINV SET U_QuePagarLastSent = NULL WHERE U_QuePagarStatus = 'FAILED'
   UPDATE ORIN SET U_QuePagarLastSent = NULL WHERE U_QuePagarStatus = 'FAILED'
   ```

4. **Check Date Filtering**
   ```sql
   -- Check documents that should be synced
   SELECT DocEntry, DocNum, UpdateDate, U_QuePagarLastSent
   FROM OINV 
   WHERE CardCode IN (SELECT U_CardCode FROM [@AFFILIATEDSUPPLIERS] WHERE U_IsActive = 'Y')
     AND DocStatus = 'O'
     AND (U_QuePagarLastSent IS NULL OR UpdateDate > U_QuePagarLastSent)
   ```

### 5. Web API Issues

#### Symptoms
- API endpoints return 500 errors
- Authentication failures
- CORS errors
- Slow response times

#### Possible Causes
- Configuration errors
- Authentication issues
- CORS misconfiguration
- Performance problems

#### Solutions

1. **Check API Configuration**
   ```json
   {
     "JwtSettings": {
       "SecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS",
       "Issuer": "SAPQuePagarIntegration",
       "Audience": "QuePagarAPI",
       "ExpirationMinutes": 60
     }
   }
   ```

2. **Test Authentication**
   ```bash
   # Test token generation
   curl -X POST "https://your-api-url/api/auth/token" \
     -H "Content-Type: application/json" \
     -d '{"username": "your_username", "password": "your_password"}'
   ```

3. **Check CORS Configuration**
   ```json
   {
     "CorsSettings": {
       "AllowedOrigins": ["https://your-frontend-url.com"],
       "AllowedMethods": ["GET", "POST"],
       "AllowedHeaders": ["Content-Type", "Authorization"]
     }
   }
   ```

4. **Monitor Performance**
   ```bash
   # Check API response times
   curl -w "@curl-format.txt" -o /dev/null -s "https://your-api-url/api/health"
   ```

### 6. Memory and Performance Issues

#### Symptoms
- High memory usage
- Slow sync operations
- Service crashes
- Timeout errors

#### Possible Causes
- Large document batches
- Memory leaks
- Inefficient queries
- Resource constraints

#### Solutions

1. **Adjust Batch Sizes**
   ```json
   {
     "ServiceSettings": {
       "MaxConcurrentDocuments": 50,
       "BatchSize": 25
     }
   }
   ```

2. **Monitor Memory Usage**
   ```cmd
   # Check memory usage
   tasklist /fi "imagename eq SAPQuePagarService.exe" /fo table
   ```

3. **Optimize Database Queries**
   ```sql
   -- Add indexes for better performance
   CREATE INDEX IX_OINV_QuePagarLastSent ON OINV (U_QuePagarLastSent)
   CREATE INDEX IX_ORIN_QuePagarLastSent ON ORIN (U_QuePagarLastSent)
   CREATE INDEX IX_AFFILIATEDSUPPLIERS_CardCode ON [@AFFILIATEDSUPPLIERS] (U_CardCode)
   ```

4. **Implement Connection Pooling**
   ```csharp
   // Configure connection pooling
   services.AddDbContext<YourDbContext>(options =>
   {
       options.UseSqlServer(connectionString, sqlOptions =>
       {
           sqlOptions.CommandTimeout(30);
           sqlOptions.EnableRetryOnFailure(3);
       });
   });
   ```

## Diagnostic Tools

### 1. Log Analysis

#### Enable Debug Logging
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "SAPQuePagarDataAccess": "Debug",
      "SAPQuePagarService": "Debug"
    }
  }
}
```

#### Log File Locations
- Service Logs: `C:\Logs\SAPQuePagarIntegration\SAPQuePagarService.log`
- Web API Logs: `C:\Logs\SAPQuePagarIntegration\SAPQuePagarWebAPI.log`
- Integration Logs: `C:\Logs\SAPQuePagarIntegration\Integration.log`

#### Log Analysis Commands
```cmd
# Search for errors
findstr /i "error" C:\Logs\SAPQuePagarIntegration\*.log

# Search for specific patterns
findstr /i "connection" C:\Logs\SAPQuePagarIntegration\*.log

# Count log entries
findstr /c:"INFO" C:\Logs\SAPQuePagarIntegration\*.log | find /c /v ""
```

### 2. Database Diagnostics

#### Check Integration Status
```sql
-- Check sync status
SELECT 
    'Invoices' as DocumentType,
    COUNT(*) as Total,
    SUM(CASE WHEN U_QuePagarLastSent IS NULL THEN 1 ELSE 0 END) as Pending,
    SUM(CASE WHEN U_QuePagarStatus = 'SUCCESS' THEN 1 ELSE 0 END) as Success,
    SUM(CASE WHEN U_QuePagarStatus = 'FAILED' THEN 1 ELSE 0 END) as Failed
FROM OINV 
WHERE CardCode IN (SELECT U_CardCode FROM [@AFFILIATEDSUPPLIERS] WHERE U_IsActive = 'Y')

UNION ALL

SELECT 
    'Credit Notes' as DocumentType,
    COUNT(*) as Total,
    SUM(CASE WHEN U_QuePagarLastSent IS NULL THEN 1 ELSE 0 END) as Pending,
    SUM(CASE WHEN U_QuePagarStatus = 'SUCCESS' THEN 1 ELSE 0 END) as Success,
    SUM(CASE WHEN U_QuePagarStatus = 'FAILED' THEN 1 ELSE 0 END) as Failed
FROM ORIN 
WHERE CardCode IN (SELECT U_CardCode FROM [@AFFILIATEDSUPPLIERS] WHERE U_IsActive = 'Y')
```

#### Check Error Logs
```sql
-- Check integration error logs
SELECT TOP 100
    U_LogDate,
    U_LogLevel,
    U_Message,
    U_DocEntry,
    U_SupplierCode,
    U_IsSuccess
FROM [@QUEPAGARLOG]
WHERE U_LogLevel = 'ERROR'
ORDER BY U_LogDate DESC
```

### 3. Network Diagnostics

#### Test Connectivity
```cmd
# Test SAP server connectivity
telnet YOUR_SAP_SERVER 1433

# Test QuePagar API connectivity
telnet quepagar.com 443

# Test DNS resolution
nslookup quepagar.com
nslookup YOUR_SAP_SERVER
```

#### Check Firewall Rules
```cmd
# Check firewall rules
netsh advfirewall firewall show rule name="SAP QuePagar Web API"
netsh advfirewall firewall show rule name="QuePagar API"
```

### 4. Performance Monitoring

#### Monitor Service Performance
```cmd
# Check service status
sc query "SAPQuePagarIntegration"

# Check service performance
perfmon /res
# Look for SAPQuePagarIntegration process
```

#### Monitor Database Performance
```sql
-- Check database performance
SELECT 
    DB_NAME(database_id) as DatabaseName,
    COUNT(*) as ActiveConnections
FROM sys.dm_exec_sessions
WHERE database_id = DB_ID()
GROUP BY database_id
```

## Recovery Procedures

### 1. Service Recovery

#### Restart Service
```cmd
# Stop service
sc stop "SAPQuePagarIntegration"

# Start service
sc start "SAPQuePagarIntegration"

# Check status
sc query "SAPQuePagarIntegration"
```

#### Reset Service Configuration
```cmd
# Delete service
sc delete "SAPQuePagarIntegration"

# Recreate service
sc create "SAPQuePagarIntegration" binPath="C:\SAPQuePagar\Service\SAPQuePagarService.exe" start=auto
```

### 2. Data Recovery

#### Reset Failed Documents
```sql
-- Reset failed documents for retry
UPDATE OINV 
SET U_QuePagarLastSent = NULL, 
    U_QuePagarStatus = 'PENDING',
    U_QuePagarError = ''
WHERE U_QuePagarStatus = 'FAILED'

UPDATE ORIN 
SET U_QuePagarLastSent = NULL, 
    U_QuePagarStatus = 'PENDING',
    U_QuePagarError = ''
WHERE U_QuePagarStatus = 'FAILED'
```

#### Clear Error Logs
```sql
-- Clear old error logs
DELETE FROM [@QUEPAGARLOG] 
WHERE U_LogDate < DATEADD(day, -30, GETDATE())
```

### 3. Configuration Recovery

#### Reset to Default Configuration
```json
{
  "IntegrationConfig": {
    "SyncIntervalMinutes": 30,
    "EnableLogging": true,
    "MaxConcurrentDocuments": 100,
    "BatchSize": 50
  }
}
```

#### Validate Configuration
```csharp
// Configuration validation
public static bool ValidateConfiguration(IntegrationConfig config)
{
    var errors = new List<string>();
    
    if (string.IsNullOrEmpty(config.QuePagarApiKey))
        errors.Add("QuePagarApiKey is required");
    
    if (string.IsNullOrEmpty(config.SAPServer))
        errors.Add("SAPServer is required");
    
    if (string.IsNullOrEmpty(config.SAPDatabase))
        errors.Add("SAPDatabase is required");
    
    if (string.IsNullOrEmpty(config.SAPUsername))
        errors.Add("SAPUsername is required");
    
    if (string.IsNullOrEmpty(config.SAPPassword))
        errors.Add("SAPPassword is required");
    
    if (string.IsNullOrEmpty(config.JwtSecretKey) || config.JwtSecretKey.Length < 32)
        errors.Add("JwtSecretKey must be at least 32 characters");
    
    return errors.Count == 0;
}
```

## Prevention Strategies

### 1. Monitoring Setup

#### Set up Alerts
```cmd
# Create event log alert
schtasks /create /tn "SAP QuePagar Alert" /tr "powershell -Command \"Get-EventLog -LogName Application -Source 'SAPQuePagarIntegration' -After (Get-Date).AddMinutes(-5) | Where-Object {$_.EntryType -eq 'Error'} | Send-MailMessage -To 'admin@company.com' -Subject 'SAP QuePagar Error' -Body 'Error detected in SAP QuePagar Integration'\"" /sc minute /mo 5
```

#### Performance Monitoring
```cmd
# Set up performance counter alert
perfmon /res
# Add counter: Process\SAPQuePagarService\Working Set
# Set alert when value exceeds threshold
```

### 2. Regular Maintenance

#### Log Rotation
```cmd
# Set up log rotation
forfiles /p "C:\Logs\SAPQuePagarIntegration" /m *.log /d -7 /c "cmd /c del @path"
```

#### Database Maintenance
```sql
-- Regular database maintenance
UPDATE STATISTICS OINV
UPDATE STATISTICS ORIN
UPDATE STATISTICS [@AFFILIATEDSUPPLIERS]
UPDATE STATISTICS [@QUEPAGARLOG]
```

### 3. Backup Procedures

#### Configuration Backup
```cmd
# Backup configuration files
xcopy "C:\SAPQuePagar\Service\appsettings.json" "C:\Backup\SAPQuePagar\Config\" /Y
xcopy "C:\SAPQuePagar\WebAPI\appsettings.json" "C:\Backup\SAPQuePagar\Config\" /Y
```

#### Database Backup
```sql
-- Backup integration tables
BACKUP DATABASE [YOUR_DATABASE] 
TO DISK = 'C:\Backup\SAPQuePagar\IntegrationTables.bak'
```

## Support Contacts

### Internal Support
- **IT Support**: support@company.com
- **SAP Administrator**: sap-admin@company.com
- **Development Team**: dev-team@company.com

### External Support
- **SAP Business One Support**: sap-support@sap.com
- **QuePagar Support**: support@quepagar.com
- **Microsoft Support**: support.microsoft.com

### Emergency Procedures
1. Check service status
2. Review error logs
3. Contact IT support
4. Escalate to development team
5. Contact external support if needed

