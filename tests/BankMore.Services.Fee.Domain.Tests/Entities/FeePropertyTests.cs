using BankMore.Services.Fee.Domain.Entities;
using BankMore.Services.Fee.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using Xunit;

namespace BankMore.Services.Fee.Domain.Tests.Entities;

/// <summary>
/// Property-based tests for Fee entity.
/// </summary>
public class FeePropertyTests
{
    /// <summary>
    /// Feature: fee-api, Property 5: Fee Record Contains Correct Event Data
    /// **Validates: Requirements 2.2, 3.2, 3.3**
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_Create_ShouldContainCorrectData(Guid transferId, Guid accountId, PositiveInt amountCents)
    {
        if (transferId == Guid.Empty || accountId == Guid.Empty)
            return true; // Skip invalid inputs

        var amount = Math.Max(0.01m, amountCents.Get / 100m);
        var money = Money.Create(amount);

        var fee = Domain.Entities.Fee.Create(transferId, accountId, money);

        return fee.TransferId == transferId &&
               fee.AccountId == accountId &&
               fee.FeeAmount.Amount == Math.Round(amount, 2);
    }

    /// <summary>
    /// Feature: fee-api, Property 6: Fee Description Default Value
    /// **Validates: Requirements 3.5**
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_Create_ShouldHaveDefaultDescription(Guid transferId, Guid accountId, PositiveInt amountCents)
    {
        if (transferId == Guid.Empty || accountId == Guid.Empty)
            return true;

        var amount = Math.Max(0.01m, amountCents.Get / 100m);
        var money = Money.Create(amount);

        var fee = Domain.Entities.Fee.Create(transferId, accountId, money);

        return fee.Description == "Transfer fee";
    }

    /// <summary>
    /// Fee creation with custom description should preserve it.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Fee_Create_WithCustomDescription_ShouldPreserveIt(Guid transferId, Guid accountId, PositiveInt amountCents, NonEmptyString description)
    {
        if (transferId == Guid.Empty || accountId == Guid.Empty)
            return true;

        // Skip whitespace-only strings (NonEmptyString can generate control chars)
        if (string.IsNullOrWhiteSpace(description.Get))
            return true;

        var amount = Math.Max(0.01m, amountCents.Get / 100m);
        var money = Money.Create(amount);

        var fee = Domain.Entities.Fee.Create(transferId, accountId, money, description.Get);

        return fee.Description == description.Get;
    }

    /// <summary>
    /// Fee creation with empty transfer ID should throw.
    /// </summary>
    [Fact]
    public void Fee_Create_WithEmptyTransferId_ShouldThrow()
    {
        var money = Money.Create(10m);

        var act = () => Domain.Entities.Fee.Create(Guid.Empty, Guid.NewGuid(), money);

        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_TRANSFER_ID");
    }

    /// <summary>
    /// Fee creation with empty account ID should throw.
    /// </summary>
    [Fact]
    public void Fee_Create_WithEmptyAccountId_ShouldThrow()
    {
        var money = Money.Create(10m);

        var act = () => Domain.Entities.Fee.Create(Guid.NewGuid(), Guid.Empty, money);

        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_ACCOUNT_ID");
    }

    /// <summary>
    /// Fee creation with zero amount should throw.
    /// </summary>
    [Fact]
    public void Fee_Create_WithZeroAmount_ShouldThrow()
    {
        var money = Money.Create(0m);

        var act = () => Domain.Entities.Fee.Create(Guid.NewGuid(), Guid.NewGuid(), money);

        act.Should().Throw<DomainException>()
            .Where(e => e.ErrorType == "INVALID_FEE_AMOUNT");
    }

    /// <summary>
    /// Fee date should be set to UTC now.
    /// </summary>
    [Fact]
    public void Fee_Create_ShouldSetFeeDateToUtcNow()
    {
        var before = DateTime.UtcNow;
        var money = Money.Create(10m);

        var fee = Domain.Entities.Fee.Create(Guid.NewGuid(), Guid.NewGuid(), money);

        var after = DateTime.UtcNow;
        fee.FeeDate.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }
}
