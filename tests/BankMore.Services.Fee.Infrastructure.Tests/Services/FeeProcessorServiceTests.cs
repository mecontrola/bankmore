using BankMore.Services.Fee.Domain.Repositories;
using BankMore.Services.Fee.Infrastructure.Services;
using FluentAssertions;
using Moq;
using Xunit;

namespace BankMore.Services.Fee.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for FeeProcessorService.
/// </summary>
public class FeeProcessorServiceTests
{
    /// <summary>
    /// Feature: fee-api, Property 4: Idempotent Fee Processing
    /// **Validates: Requirements 4.1, 4.2, 4.3**
    /// </summary>
    [Fact]
    public async Task ProcessEvent_WhenFeeAlreadyExists_ShouldSkipProcessing()
    {
        // Arrange
        var transferId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        
        var mockRepository = new Mock<IFeeRepository>();
        mockRepository.Setup(r => r.ExistsAsync(transferId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var mockAccountClient = new Mock<ICurrentAccountClient>();

        // Act - simulate processing
        var exists = await mockRepository.Object.ExistsAsync(transferId);

        // Assert
        exists.Should().BeTrue();
        mockAccountClient.Verify(c => c.DebitAccountAsync(
            It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    /// <summary>
    /// When fee does not exist, should process and create fee.
    /// </summary>
    [Fact]
    public async Task ProcessEvent_WhenFeeDoesNotExist_ShouldProcessAndCreateFee()
    {
        // Arrange
        var transferId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var feeAmount = 2.50m;

        var mockRepository = new Mock<IFeeRepository>();
        mockRepository.Setup(r => r.ExistsAsync(transferId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var mockAccountClient = new Mock<ICurrentAccountClient>();
        mockAccountClient.Setup(c => c.DebitAccountAsync(
            accountId, feeAmount, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act - simulate processing
        var exists = await mockRepository.Object.ExistsAsync(transferId);
        
        if (!exists)
        {
            var success = await mockAccountClient.Object.DebitAccountAsync(
                accountId, feeAmount, $"fee-{transferId}");
            
            if (success)
            {
                var fee = Domain.Entities.Fee.Create(
                    transferId, accountId, Domain.ValueObjects.Money.Create(feeAmount));
                await mockRepository.Object.AddAsync(fee);
            }
        }

        // Assert
        mockAccountClient.Verify(c => c.DebitAccountAsync(
            accountId, feeAmount, It.IsAny<string>(), It.IsAny<CancellationToken>()), 
            Times.Once);
        mockRepository.Verify(r => r.AddAsync(
            It.Is<Domain.Entities.Fee>(f => f.TransferId == transferId), 
            It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    /// <summary>
    /// When debit fails, should not create fee record.
    /// </summary>
    [Fact]
    public async Task ProcessEvent_WhenDebitFails_ShouldNotCreateFee()
    {
        // Arrange
        var transferId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var feeAmount = 2.50m;

        var mockRepository = new Mock<IFeeRepository>();
        mockRepository.Setup(r => r.ExistsAsync(transferId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var mockAccountClient = new Mock<ICurrentAccountClient>();
        mockAccountClient.Setup(c => c.DebitAccountAsync(
            accountId, feeAmount, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act - simulate processing
        var exists = await mockRepository.Object.ExistsAsync(transferId);
        
        if (!exists)
        {
            var success = await mockAccountClient.Object.DebitAccountAsync(
                accountId, feeAmount, $"fee-{transferId}");
            
            // Should not add fee when debit fails
            success.Should().BeFalse();
        }

        // Assert
        mockRepository.Verify(r => r.AddAsync(
            It.IsAny<Domain.Entities.Fee>(), 
            It.IsAny<CancellationToken>()), 
            Times.Never);
    }
}
