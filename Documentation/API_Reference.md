# SAP QuePagar Integration API Reference

## Base URL
```
https://your-api-url/api
```

## Authentication

All API endpoints (except `/auth/token`) require JWT authentication. Include the token in the Authorization header:

```
Authorization: Bearer YOUR_JWT_TOKEN
```

## Endpoints

### Authentication

#### POST /auth/token
Generate a JWT token for API access.

**Request Body:**
```json
{
  "username": "string",
  "password": "string",
  "company": "string" // optional
}
```

**Response:**
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2024-12-31T23:59:59Z",
  "message": "Token generated successfully"
}
```

#### GET /auth/validate
Validate the current JWT token.

**Response:**
```json
{
  "success": true,
  "message": "Token is valid",
  "username": "manager",
  "validatedAt": "2024-12-01T10:00:00Z"
}
```

#### GET /auth/info
Get information about the current token.

**Response:**
```json
{
  "username": "manager",
  "claims": {
    "sub": "manager",
    "username": "manager",
    "company": "Default",
    "iat": "1701432000",
    "exp": "1701435600"
  },
  "issuedAt": "1701432000",
  "expiresAt": "1701435600",
  "company": "Default"
}
```

### Documents

#### POST /documents/query
Query specific documents by their IDs.

**Request Body:**
```json
{
  "docIds": ["12345", "67890", "11111"]
}
```

**Response:**
```json
{
  "success": true,
  "documents": [
    {
      "documentType": "Invoice",
      "documentNumber": "12345",
      "supplierCode": "S00001",
      "supplierName": "ABC Supplier",
      "documentDate": "2024-12-01T00:00:00Z",
      "dueDate": "2024-12-31T00:00:00Z",
      "netOutcome": 1000.00,
      "amountPaid": 0.00,
      "currency": "USD",
      "creditNotesSerials": ["CN001", "CN002"],
      "compensations": [
        {
          "paymentDate": "2024-12-15T00:00:00Z",
          "amount": 500.00,
          "paymentMethod": "Transfer",
          "reference": "TXN123456"
        }
      ],
      "sapDocEntry": 12345,
      "sapDocNum": 12345
    }
  ],
  "message": "Documents retrieved successfully",
  "count": 1
}
```

#### GET /documents/affiliated
Get all documents for affiliated suppliers.

**Response:**
```json
{
  "success": true,
  "documents": [...], // Same format as query response
  "message": "Affiliated documents retrieved successfully",
  "count": 25
}
```

#### POST /documents/sync
Sync specific documents with QuePagar.

**Request Body:**
```json
{
  "docIds": ["12345", "67890"]
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "success": true,
    "message": "Documents synchronized successfully",
    "processedCount": 2,
    "sentCount": 2,
    "errors": [],
    "timestamp": "2024-12-01T10:00:00Z"
  },
  "message": "Sync operation completed"
}
```

#### GET /documents/status
Get current sync status and system information.

**Response:**
```json
{
  "success": true,
  "data": {
    "isConnected": true,
    "quePagarConnected": true,
    "affiliatedSuppliersCount": 15,
    "pendingDocumentsCount": 5,
    "lastSyncTime": "2024-12-01T09:30:00Z",
    "message": "System is operational"
  },
  "message": "Sync status retrieved successfully"
}
```

#### GET /documents/suppliers
Get list of affiliated suppliers.

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "cardCode": "S00001",
      "cardName": "ABC Supplier",
      "isActive": true,
      "createdDate": "2024-01-01T00:00:00Z",
      "lastSyncDate": "2024-12-01T09:00:00Z"
    }
  ],
  "message": "Affiliated suppliers retrieved successfully"
}
```

### Health Check

#### GET /health
Check API health status.

**Response:**
```json
{
  "status": "Healthy",
  "timestamp": "2024-12-01T10:00:00Z"
}
```

## Error Responses

All endpoints may return the following error responses:

### 400 Bad Request
```json
{
  "success": false,
  "message": "Invalid request parameters",
  "errors": ["Document IDs are required"]
}
```

### 401 Unauthorized
```json
{
  "success": false,
  "message": "Invalid SAP Business One credentials"
}
```

### 500 Internal Server Error
```json
{
  "success": false,
  "message": "Internal server error during operation"
}
```

## Data Models

### QuePagarDocument
```json
{
  "documentType": "string", // "Invoice" or "CreditNote"
  "documentNumber": "string",
  "supplierCode": "string",
  "supplierName": "string",
  "documentDate": "datetime",
  "dueDate": "datetime",
  "netOutcome": "decimal",
  "amountPaid": "decimal",
  "currency": "string",
  "creditNotesSerials": ["string"],
  "compensations": [Compensation],
  "sapDocEntry": "integer",
  "sapDocNum": "integer"
}
```

### Compensation
```json
{
  "paymentDate": "datetime",
  "amount": "decimal",
  "paymentMethod": "string",
  "reference": "string"
}
```

### AffiliatedSupplier
```json
{
  "cardCode": "string",
  "cardName": "string",
  "isActive": "boolean",
  "createdDate": "datetime",
  "lastSyncDate": "datetime"
}
```

## Rate Limiting

The API implements rate limiting to prevent abuse:
- **Requests per minute**: 100 (configurable)
- **Burst limit**: 20 requests
- **Headers**: Rate limit information is included in response headers

## CORS

The API supports CORS for web applications:
- **Allowed Origins**: Configurable (default includes localhost and quepagar.com)
- **Allowed Methods**: GET, POST, PUT, DELETE, OPTIONS
- **Allowed Headers**: Content-Type, Authorization, X-Requested-With

## Examples

### Complete Workflow

1. **Get Token**
```bash
curl -X POST "https://api.example.com/api/auth/token" \
  -H "Content-Type: application/json" \
  -d '{"username": "manager", "password": "password123"}'
```

2. **Query Documents**
```bash
curl -X POST "https://api.example.com/api/documents/query" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"docIds": ["12345", "67890"]}'
```

3. **Sync Documents**
```bash
curl -X POST "https://api.example.com/api/documents/sync" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"docIds": ["12345", "67890"]}'
```

4. **Check Status**
```bash
curl -X GET "https://api.example.com/api/documents/status" \
  -H "Authorization: Bearer YOUR_TOKEN"
```

## SDK Examples

### C# .NET
```csharp
using var client = new HttpClient();
client.BaseAddress = new Uri("https://api.example.com/api/");

// Get token
var tokenRequest = new { username = "manager", password = "password123" };
var tokenResponse = await client.PostAsJsonAsync("auth/token", tokenRequest);
var token = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>();

// Set authorization header
client.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", token.Token);

// Query documents
var queryRequest = new { docIds = new[] { "12345", "67890" } };
var documents = await client.PostAsJsonAsync("documents/query", queryRequest);
```

### JavaScript/Node.js
```javascript
const axios = require('axios');

const api = axios.create({
  baseURL: 'https://api.example.com/api/'
});

// Get token
const tokenResponse = await api.post('auth/token', {
  username: 'manager',
  password: 'password123'
});

// Set authorization header
api.defaults.headers.common['Authorization'] = `Bearer ${tokenResponse.data.token}`;

// Query documents
const documents = await api.post('documents/query', {
  docIds: ['12345', '67890']
});
```

### Python
```python
import requests

# Get token
token_response = requests.post('https://api.example.com/api/auth/token', json={
    'username': 'manager',
    'password': 'password123'
})
token = token_response.json()['token']

# Set authorization header
headers = {'Authorization': f'Bearer {token}'}

# Query documents
documents = requests.post('https://api.example.com/api/documents/query', 
    json={'docIds': ['12345', '67890']}, 
    headers=headers
)
```
