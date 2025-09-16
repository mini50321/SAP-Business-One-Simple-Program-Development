# SAP QuePagar Integration - Configuration Guide

## Overview

This guide covers all configuration options available in the SAP QuePagar Integration solution. Configuration is managed through JSON files and database settings.

## Configuration Files

### 1. Windows Service Configuration

**File**: `SAPQuePagarService/appsettings.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "IntegrationConfig": {
    "QuePagarApiKey": "YOUR_QUEPAGAR_API_KEY",
    "QuePagarBaseUrl": "https://quepagar.com/api/v1",
    "SAPServer": "YOUR_SAP_SERVER",
    "SAPDatabase": "YOUR_SAP_DATABASE",
    "SAPUsername": "YOUR_SAP_USERNAME",
    "SAPPassword": "YOUR_SAP_PASSWORD",
    "SyncIntervalMinutes": 30,
    "TokenExpirationMinutes": 60,
    "JwtSecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS",
    "EnableLogging": true,
    "LogFilePath": "C:\\Logs\\SAPQuePagarIntegration"
  },
  "ServiceSettings": {
    "ServiceName": "SAPQuePagarIntegration",
    "DisplayName": "SAP Business One QuePagar Integration",
    "Description": "Automated integration service for syncing SAP B1 documents with QuePagar",
    "SyncIntervalMinutes": 30,
    "EnableDetailedLogging": true,
    "MaxConcurrentDocuments": 100,
    "BatchSize": 50
  }
}
```

### 2. Web API Configuration

**File**: `SAPQuePagarWebAPI/appsettings.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "AllowedHosts": "*",
  "IntegrationConfig": {
    "QuePagarApiKey": "YOUR_QUEPAGAR_API_KEY",
    "QuePagarBaseUrl": "https://quepagar.com/api/v1",
    "SAPServer": "YOUR_SAP_SERVER",
    "SAPDatabase": "YOUR_SAP_DATABASE",
    "SAPUsername": "YOUR_SAP_USERNAME",
    "SAPPassword": "YOUR_SAP_PASSWORD",
    "TokenExpirationMinutes": 60,
    "JwtSecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS",
    "EnableLogging": true,
    "LogFilePath": "C:\\Logs\\SAPQuePagarWebAPI"
  },
  "JwtSettings": {
    "SecretKey": "YOUR_JWT_SECRET_KEY_AT_LEAST_32_CHARACTERS",
    "Issuer": "SAPQuePagarIntegration",
    "Audience": "QuePagarAPI",
    "ExpirationMinutes": 60
  },
  "CorsSettings": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "https://quepagar.com"
    ],
    "AllowedMethods": [
      "GET",
      "POST",
      "PUT",
      "DELETE",
      "OPTIONS"
    ],
    "AllowedHeaders": [
      "Content-Type",
      "Authorization",
      "X-Requested-With"
    ]
  },
  "RateLimiting": {
    "EnableRateLimiting": true,
    "RequestsPerMinute": 100,
    "BurstLimit": 20
  }
}
```

## Configuration Parameters

### Integration Configuration

| Parameter | Description | Default | Required |
|-----------|-------------|---------|----------|
| `QuePagarApiKey` | API key for QuePagar authentication | - | Yes |
| `QuePagarBaseUrl` | Base URL for QuePagar API | `https://quepagar.com/api/v1` | Yes |
| `SAPServer` | SAP Business One server address | - | Yes |
| `SAPDatabase` | SAP Business One database name | - | Yes |
| `SAPUsername` | SAP Business One username | - | Yes |
| `SAPPassword` | SAP Business One password | - | Yes |
| `SyncIntervalMinutes` | Sync interval in minutes | 30 | No |
| `TokenExpirationMinutes` | JWT token expiration in minutes | 60 | No |
| `JwtSecretKey` | Secret key for JWT token generation | - | Yes |
| `EnableLogging` | Enable detailed logging | true | No |
| `LogFilePath` | Path for log files | `C:\Logs\SAPQuePagarIntegration` | No |

### Service Settings

| Parameter | Description | Default | Required |
|-----------|-------------|---------|----------|
| `ServiceName` | Windows service name | `SAPQuePagarIntegration` | No |
| `DisplayName` | Windows service display name | `SAP Business One QuePagar Integration` | No |
| `Description` | Windows service description | - | No |
| `MaxConcurrentDocuments` | Maximum documents to process concurrently | 100 | No |
| `BatchSize` | Number of documents per batch | 50 | No |

### JWT Settings

| Parameter | Description | Default | Required |
|-----------|-------------|---------|----------|
| `SecretKey` | Secret key for JWT signing | - | Yes |
| `Issuer` | JWT issuer | `SAPQuePagarIntegration` | No |
| `Audience` | JWT audience | `QuePagarAPI` | No |
| `ExpirationMinutes` | Token expiration in minutes | 60 | No |

### CORS Settings

| Parameter | Description | Default | Required |
|-----------|-------------|---------|----------|
| `AllowedOrigins` | Allowed CORS origins | `["http://localhost:3000", "https://quepagar.com"]` | No |
| `AllowedMethods` | Allowed HTTP methods | `["GET", "POST", "PUT", "DELETE", "OPTIONS"]` | No |
| `AllowedHeaders` | Allowed request headers | `["Content-Type", "Authorization", "X-Requested-With"]` | No |

### Rate Limiting

| Parameter | Description | Default | Required |
|-----------|-------------|---------|----------|
| `EnableRateLimiting` | Enable rate limiting | true | No |
| `RequestsPerMinute` | Maximum requests per minute | 100 | No |
| `BurstLimit` | Burst limit for requests | 20 | No |

## Database Configuration

### Settings Table

The `@QUEPAGARSETTINGS` table stores runtime configuration:

```sql
-- Update sync interval
UPDATE [@QUEPAGARSETTINGS] 
SET U_SettingValue = '15' 
WHERE U_SettingKey = 'SyncIntervalMinutes'

-- Enable/disable logging
UPDATE [@QUEPAGARSETTINGS] 
SET U_SettingValue = 'true' 
WHERE U_SettingKey = 'EnableLogging'

-- Set log level
UPDATE [@QUEPAGARSETTINGS] 
SET U_SettingValue = 'DEBUG' 
WHERE U_SettingKey = 'LogLevel'
```

### Available Settings

| Setting Key | Description | Valid Values | Default |
|-------------|-------------|--------------|---------|
| `QuePagarApiKey` | QuePagar API key | Any string | - |
| `QuePagarBaseUrl` | QuePagar API base URL | Valid URL | `https://quepagar.com/api/v1` |
| `SyncIntervalMinutes` | Sync interval in minutes | 1-1440 | 30 |
| `TokenExpirationMinutes` | JWT token expiration | 1-1440 | 60 |
| `EnableLogging` | Enable detailed logging | true/false | true |
| `LogLevel` | Logging level | DEBUG/INFO/WARNING/ERROR | INFO |

## Environment-Specific Configuration

### Development Environment

**File**: `appsettings.Development.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "SAPQuePagarDataAccess": "Debug",
      "SAPQuePagarService": "Debug"
    }
  },
  "IntegrationConfig": {
    "QuePagarApiKey": "DEMO_API_KEY_FOR_TESTING",
    "QuePagarBaseUrl": "https://demo.quepagar.com/api/v1",
    "SAPServer": "localhost",
    "SAPDatabase": "SBODemoUS",
    "SAPUsername": "manager",
    "SAPPassword": "manager",
    "SyncIntervalMinutes": 5,
    "TokenExpirationMinutes": 30
  }
}
```

### Production Environment

**File**: `appsettings.Production.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft": "Warning",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  },
  "IntegrationConfig": {
    "SyncIntervalMinutes": 60,
    "EnableLogging": true,
    "LogFilePath": "D:\\Logs\\SAPQuePagarIntegration"
  }
}
```

## Security Configuration

### JWT Secret Key

Generate a secure JWT secret key:

```csharp
// Generate a secure random key
var key = new byte[32];
using (var rng = RandomNumberGenerator.Create())
{
    rng.GetBytes(key);
}
var base64Key = Convert.ToBase64String(key);
```

### Password Encryption

For production environments, consider encrypting sensitive configuration:

```json
{
  "IntegrationConfig": {
    "SAPPassword": "encrypted_password_here",
    "QuePagarApiKey": "encrypted_api_key_here"
  }
}
```

### Network Security

Configure firewall rules:

```cmd
# Allow inbound connections to Web API
netsh advfirewall firewall add rule name="SAP QuePagar Web API" dir=in action=allow protocol=TCP localport=5000

# Allow outbound connections to QuePagar
netsh advfirewall firewall add rule name="QuePagar API" dir=out action=allow protocol=TCP remoteport=443
```

## Performance Tuning

### Sync Performance

```json
{
  "ServiceSettings": {
    "MaxConcurrentDocuments": 200,
    "BatchSize": 100,
    "SyncIntervalMinutes": 15
  }
}
```

### Database Performance

```sql
-- Create indexes for better performance
CREATE INDEX IX_AFFILIATEDSUPPLIERS_CardCode ON [@AFFILIATEDSUPPLIERS] (U_CardCode)
CREATE INDEX IX_OINV_QuePagarLastSent ON OINV (U_QuePagarLastSent)
CREATE INDEX IX_ORIN_QuePagarLastSent ON ORIN (U_QuePagarLastSent)
```

### Memory Configuration

```json
{
  "ServiceSettings": {
    "MaxConcurrentDocuments": 50,
    "BatchSize": 25
  }
}
```

## Monitoring Configuration

### Log Levels

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "SAPQuePagarDataAccess": "Debug",
      "SAPQuePagarService": "Information",
      "Microsoft": "Warning"
    }
  }
}
```

### Health Checks

```json
{
  "HealthChecks": {
    "Enabled": true,
    "IntervalSeconds": 30,
    "TimeoutSeconds": 10
  }
}
```

## Troubleshooting Configuration

### Debug Mode

Enable debug logging:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  },
  "IntegrationConfig": {
    "EnableLogging": true
  }
}
```

### Connection Testing

Test SAP connection:

```json
{
  "IntegrationConfig": {
    "SAPServer": "test-server",
    "SAPDatabase": "test-db",
    "SAPUsername": "test-user",
    "SAPPassword": "test-password"
  }
}
```

### API Testing

Test QuePagar API:

```json
{
  "IntegrationConfig": {
    "QuePagarApiKey": "test-api-key",
    "QuePagarBaseUrl": "https://test.quepagar.com/api/v1"
  }
}
```

## Configuration Validation

### Required Fields Check

```csharp
public class ConfigurationValidator
{
    public static bool ValidateConfiguration(IntegrationConfig config)
    {
        return !string.IsNullOrEmpty(config.QuePagarApiKey) &&
               !string.IsNullOrEmpty(config.SAPServer) &&
               !string.IsNullOrEmpty(config.SAPDatabase) &&
               !string.IsNullOrEmpty(config.SAPUsername) &&
               !string.IsNullOrEmpty(config.SAPPassword) &&
               !string.IsNullOrEmpty(config.JwtSecretKey);
    }
}
```

### Connection Testing

```csharp
public class ConnectionTester
{
    public static async Task<bool> TestSAPConnection(IntegrationConfig config)
    {
        // Test SAP connection
    }
    
    public static async Task<bool> TestQuePagarConnection(IntegrationConfig config)
    {
        // Test QuePagar API connection
    }
}
```

## Best Practices

1. **Security**
   - Use encrypted configuration files
   - Rotate credentials regularly
   - Implement access controls

2. **Performance**
   - Monitor resource usage
   - Adjust batch sizes based on system capacity
   - Use appropriate log levels

3. **Reliability**
   - Implement retry mechanisms
   - Use connection pooling
   - Monitor error rates

4. **Maintainability**
   - Document configuration changes
   - Use version control for configuration files
   - Implement configuration validation

## Configuration Examples

### High-Volume Environment

```json
{
  "ServiceSettings": {
    "MaxConcurrentDocuments": 500,
    "BatchSize": 100,
    "SyncIntervalMinutes": 5
  },
  "IntegrationConfig": {
    "EnableLogging": true,
    "LogFilePath": "D:\\Logs\\SAPQuePagarIntegration"
  }
}
```

### Low-Volume Environment

```json
{
  "ServiceSettings": {
    "MaxConcurrentDocuments": 50,
    "BatchSize": 25,
    "SyncIntervalMinutes": 60
  },
  "IntegrationConfig": {
    "EnableLogging": false
  }
}
```

### Development Environment

```json
{
  "ServiceSettings": {
    "SyncIntervalMinutes": 1
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```
