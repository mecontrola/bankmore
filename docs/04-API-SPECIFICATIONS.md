# 04 - API Specifications

[← Back to Index](README.md) | [Previous: Database](03-DATABASE.md) | [Next: Security →](05-SECURITY.md)

---

## 📑 Table of Contents

1. [RESTful + HATEOAS + HAL](#restful-hateoas-hal)
2. [Current Account API](#current-account-api)
3. [Transfer API](#transfer-api)
4. [Fee API](#fee-api)
5. [Error Handling](#error-handling)
6. [API Versioning](#api-versioning)

---

## 🔗 RESTful + HATEOAS + HAL

### HAL (Hypertext Application Language)

HAL is a simple format that gives a consistent way to hyperlink between resources in your API.

#### HAL Response Structure
```csharp
public class HalResource
{
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = new();
    
    [JsonPropertyName("_embedded")]
    public Dictionary<string, object> Embedded { get; set; } = new();
    
    public void AddLink(string rel, string href, string method = "GET", string title = null)
    {
        Links[rel] = new HalLink
        {
            Href = href,
            Method = method,
            Title = title
        };
    }
}

public class HalLink
{
    [JsonPropertyName("href")]
    public string Href { get; set; }
    
    [JsonPropertyName("method")]
    public string Method { get; set; }
    
    [JsonPropertyName("title")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Title { get; set; }
}
```

---

## 🏦 Current Account API

### Base URL
```
https://api.bankmore.com/v1/accounts
```

### 1. Create Account

**Endpoint:** `POST /api/v1/accounts`

**Request:**
```json
{
  "document": "12345678901",
  "name": "John Doe",
  "password": "SecurePass@123"
}
```

**Response (201 Created):**
```json
{
  "accountNumber": "0001-00001",
  "name": "John Doe",
  "isActive": true,
  "createdAt": "2026-01-30T10:00:00Z",
  "_links": {
    "self": {
      "href": "/api/v1/accounts/1",
      "method": "GET"
    },
    "balance": {
      "href": "/api/v1/accounts/1/balance",
      "method": "GET",
      "title": "Get account balance"
    },
    "transactions": {
      "href": "/api/v1/accounts/1/transactions",
      "method": "GET",
      "title": "List transactions"
    },
    "deposit": {
      "href": "/api/v1/accounts/1/transactions",
      "method": "POST",
      "title": "Make a deposit"
    },
    "deactivate": {
      "href": "/api/v1/accounts/1",
      "method": "DELETE",
      "title": "Deactivate account"
    },
    "export-data": {
      "href": "/api/v1/accounts/1/export",
      "method": "GET",
      "title": "Export personal data (LGPD)"
    }
  }
}
```

---

### 2. Login

**Endpoint:** `POST /api/v1/auth/login`

**Request:**
```json
{
  "identification": "12345678901",
  "password": "SecurePass@123"
}
```

**Response (200 OK):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresIn": 3600,
  "tokenType": "Bearer",
  "account": {
    "accountNumber": "0001-00001",
    "name": "John Doe"
  },
  "_links": {
    "self": {
      "href": "/api/v1/auth/login",
      "method": "POST"
    },
    "account": {
      "href": "/api/v1/accounts/1",
      "method": "GET",
      "title": "View account details"
    },
    "refresh": {
      "href": "/api/v1/auth/refresh",
      "method": "POST",
      "title": "Refresh access token"
    }
  }
}
```

---

### 3. Get Balance

**Endpoint:** `GET /api/v1/accounts/{id}/balance`

**Headers:**
```
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "accountNumber": "0001-00001",
  "holderName": "John Doe",
  "balance": 1250.75,
  "currency": "BRL",
  "queryTimestamp": "2026-01-30T15:45:30Z",
  "_links": {
    "self": {
      "href": "/api/v1/accounts/1/balance",
      "method": "GET"
    },
    "account": {
      "href": "/api/v1/accounts/1",
      "method": "GET",
      "title": "Account details"
    },
    "transactions": {
      "href": "/api/v1/accounts/1/transactions",
      "method": "GET",
      "title": "View transaction history"
    },
    "deposit": {
      "href": "/api/v1/accounts/1/transactions",
      "method": "POST",
      "title": "Make a deposit"
    },
    "withdraw": {
      "href": "/api/v1/accounts/1/transactions",
      "method": "POST",
      "title": "Make a withdrawal"
    },
    "transfer": {
      "href": "/api/v1/transfers",
      "method": "POST",
      "title": "Create a transfer"
    }
  }
}
```

---

### 4. Execute Transaction

**Endpoint:** `POST /api/v1/accounts/{id}/transactions`

**Headers:**
```
Authorization: Bearer {token}
X-Idempotency-Key: {uuid}
```

**Request:**
```json
{
  "requestId": "550e8400-e29b-41d4-a716-446655440000",
  "type": "C",
  "amount": 100.50,
  "description": "Salary deposit"
}
```

**Response (204 No Content)**

---

### 5. List Transactions (Paginated)

**Endpoint:** `GET /api/v1/accounts/{id}/transactions?page=1&pageSize=20`

**Response (200 OK):**
```json
{
  "page": 1,
  "pageSize": 20,
  "totalPages": 5,
  "totalItems": 95,
  "_links": {
    "self": {
      "href": "/api/v1/accounts/1/transactions?page=1&pageSize=20",
      "method": "GET"
    },
    "account": {
      "href": "/api/v1/accounts/1",
      "method": "GET"
    },
    "next": {
      "href": "/api/v1/accounts/1/transactions?page=2&pageSize=20",
      "method": "GET"
    },
    "last": {
      "href": "/api/v1/accounts/1/transactions?page=5&pageSize=20",
      "method": "GET"
    }
  },
  "_embedded": {
    "transactions": [
      {
        "id": 1,
        "type": "C",
        "amount": 100.50,
        "date": "2026-01-30T10:00:00Z",
        "description": "Salary deposit",
        "_links": {
          "self": {
            "href": "/api/v1/accounts/1/transactions/1",
            "method": "GET"
          }
        }
      }
    ]
  }
}
```

---

## 💸 Transfer API

### Base URL
```
https://api.bankmore.com/v1/transfers
```

### 1. Create Transfer

**Endpoint:** `POST /api/v1/transfers`

**Headers:**
```
Authorization: Bearer {token}
X-Idempotency-Key: {uuid}
```

**Request:**
```json
{
  "requestId": "550e8400-e29b-41d4-a716-446655440001",
  "destinationAccountNumber": "0001-00002",
  "amount": 500.00,
  "description": "Payment for services"
}
```

**Response (201 Created):**
```json
{
  "id": 1,
  "sourceAccountNumber": "0001-00001",
  "destinationAccountNumber": "0001-00002",
  "amount": 500.00,
  "fee": 2.00,
  "totalAmount": 502.00,
  "status": "Completed",
  "transferDate": "2026-01-30T14:30:00Z",
  "_links": {
    "self": {
      "href": "/api/v1/transfers/1",
      "method": "GET"
    },
    "source-account": {
      "href": "/api/v1/accounts/1",
      "method": "GET",
      "title": "Source account"
    },
    "destination-account": {
      "href": "/api/v1/accounts/2",
      "method": "GET",
      "title": "Destination account"
    },
    "fee-details": {
      "href": "/api/v1/transfers/1/fee",
      "method": "GET",
      "title": "Fee breakdown"
    }
  }
}
```

---

## 💰 Fee API

### Base URL
```
https://api.bankmore.com/v1/fees
```

### 1. Get Fee Details

**Endpoint:** `GET /api/v1/fees/{transferId}`

**Response (200 OK):**
```json
{
  "transferId": 1,
  "accountId": 1,
  "feeAmount": 2.00,
  "feeDate": "2026-01-30T14:30:05Z",
  "description": "Transfer fee",
  "_links": {
    "self": {
      "href": "/api/v1/fees/1",
      "method": "GET"
    },
    "transfer": {
      "href": "/api/v1/transfers/1",
      "method": "GET",
      "title": "Related transfer"
    },
    "account": {
      "href": "/api/v1/accounts/1",
      "method": "GET",
      "title": "Charged account"
    }
  }
}
```

---

## ❌ Error Handling

### Standard Error Response

```json
{
  "type": "INVALID_ACCOUNT",
  "message": "Account not found or inactive",
  "details": {
    "field": "accountId",
    "value": "999"
  },
  "timestamp": "2026-01-30T15:45:30Z",
  "path": "/api/v1/accounts/999",
  "correlationId": "550e8400-e29b-41d4-a716-446655440000",
  "_links": {
    "help": {
      "href": "/api/v1/docs/errors/INVALID_ACCOUNT",
      "method": "GET",
      "title": "Error documentation"
    }
  }
}
```

### Error Types

| Type | HTTP Status | Description |
|------|-------------|-------------|
| INVALID_DOCUMENT | 400 | Invalid CPF/document |
| DUPLICATE_DOCUMENT | 400 | Document already registered |
| INVALID_ACCOUNT | 400 | Account not found |
| INACTIVE_ACCOUNT | 400 | Account is inactive |
| INVALID_VALUE | 400 | Invalid amount (negative or zero) |
| INVALID_TYPE | 400 | Invalid transaction type |
| INSUFFICIENT_FUNDS | 400 | Insufficient balance |
| USER_UNAUTHORIZED | 401 | Invalid credentials |
| UNAUTHORIZED | 403 | Invalid or expired token |
| MISSING_IDEMPOTENCY_KEY | 400 | Idempotency key required |
| RATE_LIMIT_EXCEEDED | 429 | Too many requests |
| INTERNAL_ERROR | 500 | Server error |

---

## 🔢 API Versioning

### URL Versioning (Recommended)

```
https://api.bankmore.com/v1/accounts
https://api.bankmore.com/v2/accounts
```

### Header Versioning (Alternative)

```
GET /api/accounts
Accept: application/vnd.bankmore.v1+json
```

### Version Support Policy

- **v1:** Current stable version
- **v2:** Future version (when available)
- **Deprecation:** 6 months notice before removing old versions

---

[← Back to Index](README.md) | [Previous: Database](03-DATABASE.md) | [Next: Security →](05-SECURITY.md)