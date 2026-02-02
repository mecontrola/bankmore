# 06 - LGPD/GDPR Compliance

[← Back to Index](README.md) | [Previous: Security](05-SECURITY.md) | [Next: Logging →](07-LOGGING.md)

---

## 📑 Table of Contents

1. [LGPD Overview](#lgpd-overview)
2. [Data Protection Principles](#data-protection-principles)
3. [Personal Data Inventory](#personal-data-inventory)
4. [Data Subject Rights](#data-subject-rights)
5. [Consent Management](#consent-management)
6. [Implementation](#implementation)

---

## 🇧🇷 LGPD Overview

### What is LGPD?

**LGPD** (Lei Geral de Proteção de Dados) is Brazil's General Data Protection Law.

**Effective:** September 18, 2020  
**Authority:** ANPD (Autoridade Nacional de Proteção de Dados)

### 10 Principles

1. **Purpose** - Specific legitimate purpose
2. **Adequacy** - Compatible with purpose
3. **Necessity** - Minimal necessary data
4. **Free Access** - Data subjects can access their data
5. **Data Quality** - Accurate and up-to-date
6. **Transparency** - Clear information
7. **Security** - Technical measures
8. **Prevention** - Prevent damage
9. **Non-Discrimination** - No discriminatory use
10. **Accountability** - Demonstrate compliance

---

## 🔒 Data Protection Principles

### Legal Basis

```csharp
public enum LegalBasis
{
    Consent,                  // Explicit consent
    ContractualObligation,    // Contract execution
    LegalObligation,          // Legal requirement
    ProtectionOfLife,         // Vital interests
    PublicInterest,           // Public task
    LegitimateInterest        // Legitimate interest
}
```

### Data Minimization

✅ **Collect:**
- Document (CPF) - Identification
- Name - Account holder
- Password - Authentication

❌ **Don't Collect:**
- Address
- Phone number
- Email
- Birth date
- Demographic data

---

## 📊 Personal Data Inventory

| Data | Classification | Legal Basis | Retention | Encryption |
|------|----------------|-------------|-----------|------------|
| Document (CPF) | Sensitive | Contractual | 5 years | ✅ Yes |
| Name | Personal | Contractual | 5 years | ❌ No |
| Password Hash | Personal | Contractual | Account lifetime | ✅ Yes |
| Account Number | Identifier | Contractual | 5 years | ❌ No |
| Transactions | Financial | Contractual | 5 years | ❌ No |
| Access Logs | Usage | Legitimate Interest | 6 months | ❌ No |
| Audit Logs | Compliance | Legal Obligation | 7 years | ❌ No |

---

## 👤 Data Subject Rights

### 1. Right to Access

**API Endpoint:** `GET /api/accounts/{id}/export`

Export all personal data in machine-readable format (JSON, CSV, XML).

```json
{
  "personal": {
    "name": "John Doe",
    "document": "***456**01",
    "accountNumber": "0001-00001",
    "createdAt": "2026-01-15T10:00:00Z"
  },
  "transactions": [...],
  "consents": [...],
  "exportedAt": "2026-01-31T12:00:00Z"
}
```

### 2. Right to Erasure (Right to be Forgotten)

**API Endpoint:** `DELETE /api/accounts/{id}/gdpr-delete`

Two approaches:
- **Anonymization**: Keep transactional data, anonymize personal data
- **Full Deletion**: Remove all data (after retention period)

```csharp
public class DeleteAccountCommand : ICommand
{
    public int AccountId { get; set; }
    public string Reason { get; set; }
    public bool AnonymizeInsteadOfDelete { get; set; }
}
```

### 3. Right to Rectification

**API Endpoint:** `PUT /api/accounts/{id}`

Allow users to update their personal data.

### 4. Right to Portability

Export data in standard format (JSON, CSV, XML) for transfer to another service.

### 5. Right to Object

Allow users to object to certain processing activities.

---

## ✅ Consent Management

### Consent Entity

```csharp
public class DataProcessingConsent : Entity
{
    public int AccountId { get; private set; }
    public LegalBasis LegalBasis { get; private set; }
    public string Purpose { get; private set; }
    public DateTime ConsentDate { get; private set; }
    public DateTime? RevokedDate { get; private set; }
    public bool IsActive { get; private set; }
    public string ConsentText { get; private set; }
    public string IpAddress { get; private set; }
    
    public void Revoke()
    {
        IsActive = false;
        RevokedDate = DateTime.UtcNow;
    }
}
```

### Obtaining Consent

During account creation:

```json
{
  "document": "12345678901",
  "name": "John Doe",
  "password": "SecurePass@123",
  "consents": [
    {
      "purpose": "Account management and transaction processing",
      "legalBasis": "ContractualObligation",
      "consentText": "I agree to the processing of my personal data..."
    }
  ]
}
```

---

## 💻 Implementation

### Data Protection Service

```csharp
public interface IDataProtectionService
{
    Task<string> EncryptAsync(string data);
    Task<string> DecryptAsync(string encryptedData);
    Task<string> AnonymizeAsync(string data);
    Task<string> PseudonymizeAsync(string data);
}

public class DataProtectionService : IDataProtectionService
{
    private readonly IDataProtectionProvider _protectionProvider;
    
    public async Task<string> EncryptAsync(string data)
    {
        var protector = _protectionProvider.CreateProtector("PersonalData");
        return await Task.FromResult(protector.Protect(data));
    }
    
    public async Task<string> AnonymizeAsync(string data)
    {
        return await Task.FromResult("***ANONYMIZED***");
    }
    
    public async Task<string> PseudonymizeAsync(string data)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
        return await Task.FromResult(Convert.ToBase64String(hash));
    }
}
```

### Export Account Data

```csharp
public class ExportAccountDataQueryHandler 
    : IQueryHandler<ExportAccountDataQuery, AccountDataExport>
{
    public async Task<AccountDataExport> HandleAsync(ExportAccountDataQuery query)
    {
        var account = await _repository.GetByIdWithAllDataAsync(query.AccountId);
        
        return new AccountDataExport
        {
            Personal = new PersonalData
            {
                Name = account.Name,
                Document = MaskDocument(account.Document),
                AccountNumber = account.AccountNumber,
                CreatedAt = account.CreatedAt
            },
            Transactions = account.Transactions.Select(t => new TransactionData
            {
                Type = t.Type.ToString(),
                Amount = t.Amount,
                Date = t.Date
            }).ToList(),
            Consents = account.Consents.Select(c => new ConsentData
            {
                Purpose = c.Purpose,
                ConsentDate = c.ConsentDate,
                IsActive = c.IsActive
            }).ToList(),
            ExportedAt = DateTime.UtcNow
        };
    }
    
    private string MaskDocument(string document)
    {
        if (document.Length < 6) return "***";
        return document.Substring(0, 3) + "***" + document.Substring(document.Length - 2);
    }
}
```

### Delete Account (Right to Erasure)

```csharp
public class DeleteAccountCommandHandler : ICommandHandler<DeleteAccountCommand>
{
    public async Task HandleAsync(DeleteAccountCommand command)
    {
        var account = await _repository.GetByIdAsync(command.AccountId);
        
        if (command.AnonymizeInsteadOfDelete)
        {
            // Anonymize personal data, keep transactional records
            account.Name = await _dataProtection.AnonymizeAsync(account.Name);
            account.Document = await _dataProtection.PseudonymizeAsync(account.Document);
            account.IsActive = false;
            account.DeletedAt = DateTime.UtcNow;
            
            await _repository.UpdateAsync(account);
        }
        else
        {
            // Full deletion (only after retention period)
            await _repository.DeleteAsync(account);
        }
        
        // Log the deletion for audit
        await _audit.LogAsync(new AuditLog
        {
            Action = "DELETE_ACCOUNT",
            EntityType = "CurrentAccount",
            EntityId = command.AccountId.ToString(),
            Details = $"Reason: {command.Reason}"
        });
    }
}
```

---

## 📝 Privacy Notice

Users must be informed:

1. **Data Controller:** BankMore Fintech
2. **Contact:** privacy@bankmore.com
3. **DPO (Data Protection Officer):** dpo@bankmore.com
4. **Purpose:** Account management, transaction processing
5. **Legal Basis:** Contractual obligation
6. **Retention:** 5 years after account closure
7. **Sharing:** No third-party sharing
8. **Rights:** Access, rectification, erasure, portability
9. **Security:** Encryption, access controls, audit logs
10. **Complaints:** ANPD (Autoridade Nacional de Proteção de Dados)

---

## 🔐 Security Measures

### Technical Measures

✅ Encryption at rest (sensitive data)  
✅ Encryption in transit (TLS 1.3)  
✅ Password hashing (Argon2id)  
✅ Access controls (JWT)  
✅ Audit logging  
✅ Regular backups  
✅ Intrusion detection  

### Organizational Measures

✅ Data protection policies  
✅ Employee training  
✅ Access management  
✅ Incident response plan  
✅ Regular audits  
✅ Vendor management  

---

[← Back to Index](README.md) | [Previous: Security](05-SECURITY.md) | [Next: Logging →](07-LOGGING.md)