using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Entities;

/// <summary>
/// Feature: bankmore-foundation
/// Property 6: Audit Log Completeness and Integrity
/// Property 21: Audit Signature Verification Round-Trip
/// **Validates: Requirements 11.1, 11.3, 11.4**
/// 
/// Property 6: Audit Log Completeness and Integrity
/// *For any* write operation (create, update, delete) on a tracked entity, an AuditLog entry 
/// should be created containing: action, entityType, entityId, userId, userName, timestamp, 
/// changes (JSON), ipAddress, userAgent, correlationId, and a valid HMAC-SHA256 signature.
/// 
/// Property 21: Audit Signature Verification Round-Trip
/// *For any* AuditLog entry with a generated signature, calling VerifySignature() with the 
/// same signing secret should return true. Modifying any signed field and calling 
/// VerifySignature() should return false.
/// </summary>
public class AuditLogPropertyTests
{
    private const string DefaultSigningSecret = "test-signing-secret-for-property-tests";

    #region Helper Methods

    /// <summary>
    /// Generates a non-empty string from a NonEmptyString, ensuring it's not null.
    /// </summary>
    private static string GetNonEmptyString(NonEmptyString value) => value.Get;

    /// <summary>
    /// Generates a valid action string from a byte seed.
    /// </summary>
    private static string GenerateAction(byte seed)
    {
        var actions = new[] { "CREATE", "UPDATE", "DELETE", "READ" };
        return actions[seed % actions.Length];
    }

    /// <summary>
    /// Generates a valid entity type string from a byte seed.
    /// </summary>
    private static string GenerateEntityType(byte seed)
    {
        var entityTypes = new[] { "CurrentAccount", "Transaction", "Transfer", "Fee", "DataProcessingConsent" };
        return entityTypes[seed % entityTypes.Length];
    }


    /// <summary>
    /// Generates a valid IP address string from a byte seed.
    /// </summary>
    private static string GenerateIpAddress(byte seed)
    {
        return $"{seed}.{(seed + 1) % 256}.{(seed + 2) % 256}.{(seed + 3) % 256}";
    }

    /// <summary>
    /// Generates a valid user agent string from a byte seed.
    /// </summary>
    private static string GenerateUserAgent(byte seed)
    {
        var userAgents = new[]
        {
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36",
            "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15",
            "Mozilla/5.0 (Linux; Android 10) AppleWebKit/537.36",
            "PostmanRuntime/7.29.0",
            "curl/7.79.1"
        };
        return userAgents[seed % userAgents.Length];
    }

    /// <summary>
    /// Generates a valid correlation ID from a byte seed.
    /// </summary>
    private static string GenerateCorrelationId(byte seed)
    {
        return $"{seed:X2}{seed + 1:X2}{seed + 2:X2}{seed + 3:X2}-{seed + 4:X2}{seed + 5:X2}-{seed + 6:X2}{seed + 7:X2}-{seed + 8:X2}{seed + 9:X2}-{seed + 10:X2}{seed + 11:X2}{seed + 12:X2}{seed + 13:X2}{seed + 14:X2}{seed + 15:X2}";
    }

    /// <summary>
    /// Generates a valid JSON changes string from a byte seed.
    /// </summary>
    private static string GenerateChanges(byte seed)
    {
        return $"{{\"field{seed}\": \"value{seed}\", \"oldValue\": \"{seed}\", \"newValue\": \"{seed + 1}\"}}";
    }

    #endregion

    #region Property 6: Audit Log Completeness and Integrity

    /// <summary>
    /// Feature: bankmore-foundation, Property 6: Audit Log Completeness and Integrity
    /// **Validates: Requirements 11.1, 11.3**
    /// 
    /// For any valid input parameters, AuditLog.Create() should produce an entry with all
    /// required 5W1H fields populated and a valid signature.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_Create_ShouldPopulateAllRequiredFields(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString userId,
        NonEmptyString userName,
        NonEmptyString changes,
        byte ipSeed,
        byte userAgentSeed,
        NonEmptyString correlationId,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: GetNonEmptyString(userId),
            userName: GetNonEmptyString(userName),
            changes: GetNonEmptyString(changes),
            ipAddress: GenerateIpAddress(ipSeed),
            userAgent: GenerateUserAgent(userAgentSeed),
            correlationId: GetNonEmptyString(correlationId),
            signingSecret: GetNonEmptyString(signingSecret));

        // Verify all 5W1H fields are present
        // Who: UserId, UserName
        var hasWho = auditLog.UserId == GetNonEmptyString(userId) &&
                     auditLog.UserName == GetNonEmptyString(userName);

        // What: Action, EntityType, EntityId, Changes
        var hasWhat = auditLog.Action == GetNonEmptyString(action) &&
                      auditLog.EntityType == GetNonEmptyString(entityType) &&
                      auditLog.EntityId == GetNonEmptyString(entityId) &&
                      auditLog.Changes == GetNonEmptyString(changes);

        // When: Timestamp
        var hasWhen = auditLog.Timestamp != default &&
                      auditLog.Timestamp <= DateTime.UtcNow &&
                      auditLog.Timestamp >= DateTime.UtcNow.AddMinutes(-1);

        // Where: IpAddress
        var hasWhere = auditLog.IpAddress == GenerateIpAddress(ipSeed);

        // How: UserAgent, CorrelationId
        var hasHow = auditLog.UserAgent == GenerateUserAgent(userAgentSeed) &&
                     auditLog.CorrelationId == GetNonEmptyString(correlationId);

        // Signature should be present and non-empty
        var hasSignature = !string.IsNullOrEmpty(auditLog.Signature);

        return hasWho && hasWhat && hasWhen && hasWhere && hasHow && hasSignature;
    }


    /// <summary>
    /// Feature: bankmore-foundation, Property 6: Audit Log Completeness and Integrity
    /// **Validates: Requirements 11.1, 11.3**
    /// 
    /// For any AuditLog created via Create(), the signature should be verifiable
    /// with the same signing secret.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_Create_ShouldGenerateVerifiableSignature(
        byte actionSeed,
        byte entityTypeSeed,
        NonEmptyString entityId,
        NonEmptyString userId,
        NonEmptyString userName,
        byte changesSeed,
        byte ipSeed,
        byte userAgentSeed,
        byte correlationIdSeed,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GenerateAction(actionSeed),
            entityType: GenerateEntityType(entityTypeSeed),
            entityId: GetNonEmptyString(entityId),
            userId: GetNonEmptyString(userId),
            userName: GetNonEmptyString(userName),
            changes: GenerateChanges(changesSeed),
            ipAddress: GenerateIpAddress(ipSeed),
            userAgent: GenerateUserAgent(userAgentSeed),
            correlationId: GenerateCorrelationId(correlationIdSeed),
            signingSecret: GetNonEmptyString(signingSecret));

        // The signature should be verifiable with the same secret
        return auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 6: Audit Log Completeness and Integrity
    /// **Validates: Requirements 11.1, 11.3**
    /// 
    /// For any AuditLog, the signature should be a valid Base64 string representing
    /// an HMAC-SHA256 hash (32 bytes).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_Signature_ShouldBeValidBase64WithCorrectLength(
        byte actionSeed,
        byte entityTypeSeed,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GenerateAction(actionSeed),
            entityType: GenerateEntityType(entityTypeSeed),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Signature should be valid Base64
        byte[] signatureBytes;
        try
        {
            signatureBytes = Convert.FromBase64String(auditLog.Signature);
        }
        catch (FormatException)
        {
            return false;
        }

        // HMAC-SHA256 produces 32 bytes
        return signatureBytes.Length == 32;
    }

    #endregion

    #region Property 21: Audit Signature Verification Round-Trip

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry with a generated signature, calling VerifySignature() 
    /// with the same signing secret should return true.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_VerifySignature_WithSameSecret_ShouldReturnTrue(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{\"test\": \"value\"}",
            ipAddress: "192.168.1.1",
            userAgent: "Mozilla/5.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        return auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }


    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, calling VerifySignature() with a different signing secret 
    /// should return false.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_VerifySignature_WithDifferentSecret_ShouldReturnFalse(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret1,
        NonEmptyString signingSecret2)
    {
        // Skip if secrets happen to be the same
        if (GetNonEmptyString(signingSecret1) == GetNonEmptyString(signingSecret2))
            return true;

        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{\"test\": \"value\"}",
            ipAddress: "192.168.1.1",
            userAgent: "Mozilla/5.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret1));

        // Verification with different secret should fail
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret2));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the Action field should cause signature 
    /// verification to fail.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_ModifyAction_ShouldFailVerification(
        NonEmptyString originalAction,
        NonEmptyString modifiedAction,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        // Skip if actions happen to be the same
        if (GetNonEmptyString(originalAction) == GetNonEmptyString(modifiedAction))
            return true;

        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(originalAction),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Modify the action field
        auditLog.Action = GetNonEmptyString(modifiedAction);

        // Verification should fail after modification
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the EntityType field should cause signature 
    /// verification to fail.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_ModifyEntityType_ShouldFailVerification(
        NonEmptyString action,
        NonEmptyString originalEntityType,
        NonEmptyString modifiedEntityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        // Skip if entity types happen to be the same
        if (GetNonEmptyString(originalEntityType) == GetNonEmptyString(modifiedEntityType))
            return true;

        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(originalEntityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Modify the entity type field
        auditLog.EntityType = GetNonEmptyString(modifiedEntityType);

        // Verification should fail after modification
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }


    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the EntityId field should cause signature 
    /// verification to fail.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_ModifyEntityId_ShouldFailVerification(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString originalEntityId,
        NonEmptyString modifiedEntityId,
        NonEmptyString signingSecret)
    {
        // Skip if entity IDs happen to be the same
        if (GetNonEmptyString(originalEntityId) == GetNonEmptyString(modifiedEntityId))
            return true;

        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(originalEntityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Modify the entity ID field
        auditLog.EntityId = GetNonEmptyString(modifiedEntityId);

        // Verification should fail after modification
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the UserId field should cause signature 
    /// verification to fail.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_ModifyUserId_ShouldFailVerification(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString originalUserId,
        NonEmptyString modifiedUserId,
        NonEmptyString signingSecret)
    {
        // Skip if user IDs happen to be the same
        if (GetNonEmptyString(originalUserId) == GetNonEmptyString(modifiedUserId))
            return true;

        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: GetNonEmptyString(originalUserId),
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Modify the user ID field
        auditLog.UserId = GetNonEmptyString(modifiedUserId);

        // Verification should fail after modification
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the Changes field should cause signature 
    /// verification to fail.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_ModifyChanges_ShouldFailVerification(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString originalChanges,
        NonEmptyString modifiedChanges,
        NonEmptyString signingSecret)
    {
        // Skip if changes happen to be the same
        if (GetNonEmptyString(originalChanges) == GetNonEmptyString(modifiedChanges))
            return true;

        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: GetNonEmptyString(originalChanges),
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Modify the changes field
        auditLog.Changes = GetNonEmptyString(modifiedChanges);

        // Verification should fail after modification
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }


    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the Timestamp field should cause signature 
    /// verification to fail.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AuditLog_ModifyTimestamp_ShouldFailVerification(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret,
        PositiveInt minutesOffset)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        var originalTimestamp = auditLog.Timestamp;

        // Modify the timestamp field (add at least 1 minute to ensure it's different)
        auditLog.Timestamp = originalTimestamp.AddMinutes(minutesOffset.Get);

        // Verification should fail after modification
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    #endregion

    #region Additional Signature Integrity Tests

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, verification should be deterministic - calling VerifySignature
    /// multiple times with the same secret should always return the same result.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool AuditLog_VerifySignature_ShouldBeDeterministic(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Verify multiple times
        var result1 = auditLog.VerifySignature(GetNonEmptyString(signingSecret));
        var result2 = auditLog.VerifySignature(GetNonEmptyString(signingSecret));
        var result3 = auditLog.VerifySignature(GetNonEmptyString(signingSecret));

        // All results should be true and identical
        return result1 && result2 && result3;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, GenerateSignature should be deterministic - calling it
    /// multiple times with the same secret should produce the same signature.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool AuditLog_GenerateSignature_ShouldBeDeterministic(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Generate signature multiple times
        var signature1 = auditLog.GenerateSignature(GetNonEmptyString(signingSecret));
        var signature2 = auditLog.GenerateSignature(GetNonEmptyString(signingSecret));
        var signature3 = auditLog.GenerateSignature(GetNonEmptyString(signingSecret));

        // All signatures should be identical
        return signature1 == signature2 && signature2 == signature3;
    }


    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any two AuditLog entries with different data, they should produce different signatures.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool AuditLog_DifferentData_ShouldProduceDifferentSignatures(
        NonEmptyString action1,
        NonEmptyString action2,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        // Skip if actions happen to be the same
        if (GetNonEmptyString(action1) == GetNonEmptyString(action2))
            return true;

        var auditLog1 = AuditLog.Create(
            action: GetNonEmptyString(action1),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        var auditLog2 = AuditLog.Create(
            action: GetNonEmptyString(action2),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Different data should produce different signatures
        return auditLog1.Signature != auditLog2.Signature;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 21: Audit Signature Verification Round-Trip
    /// **Validates: Requirements 11.4**
    /// 
    /// For any AuditLog entry, modifying the signature directly should cause verification to fail.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool AuditLog_ModifySignature_ShouldFailVerification(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret,
        byte bytePosition)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: "user-123",
            userName: "Test User",
            changes: "{}",
            ipAddress: "127.0.0.1",
            userAgent: "TestAgent/1.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: GetNonEmptyString(signingSecret));

        // Modify the signature
        var signatureBytes = Convert.FromBase64String(auditLog.Signature);
        var position = bytePosition % signatureBytes.Length;
        signatureBytes[position] ^= 0xFF; // Flip all bits at this position
        auditLog.Signature = Convert.ToBase64String(signatureBytes);

        // Verification should fail with modified signature
        return !auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 6: Audit Log Completeness and Integrity
    /// **Validates: Requirements 11.1, 11.3**
    /// 
    /// For any AuditLog entry with null optional fields, the signature should still be
    /// generated and verifiable.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool AuditLog_WithNullOptionalFields_ShouldStillBeVerifiable(
        NonEmptyString action,
        NonEmptyString entityType,
        NonEmptyString entityId,
        NonEmptyString signingSecret)
    {
        var auditLog = AuditLog.Create(
            action: GetNonEmptyString(action),
            entityType: GetNonEmptyString(entityType),
            entityId: GetNonEmptyString(entityId),
            userId: null,
            userName: null,
            changes: null,
            ipAddress: null,
            userAgent: null,
            correlationId: null,
            signingSecret: GetNonEmptyString(signingSecret));

        // Signature should still be generated and verifiable
        return !string.IsNullOrEmpty(auditLog.Signature) &&
               auditLog.VerifySignature(GetNonEmptyString(signingSecret));
    }

    #endregion
}
