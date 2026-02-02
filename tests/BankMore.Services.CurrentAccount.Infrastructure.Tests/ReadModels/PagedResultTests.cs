using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;
using FluentAssertions;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.ReadModels;

/// <summary>
/// Unit tests for PagedResult class.
/// Tests pagination calculations and helper properties.
/// </summary>
public class PagedResultTests
{
    [Theory]
    [InlineData(100, 10, 10)]
    [InlineData(25, 10, 3)]
    [InlineData(1, 10, 1)]
    [InlineData(0, 10, 0)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    public void TotalPages_ShouldCalculateCorrectly(int totalCount, int pageSize, int expectedTotalPages)
    {
        // Arrange
        var pagedResult = new PagedResult<object>
        {
            TotalCount = totalCount,
            PageSize = pageSize
        };

        // Act & Assert
        pagedResult.TotalPages.Should().Be(expectedTotalPages);
    }

    [Fact]
    public void TotalPages_WithZeroPageSize_ShouldReturnZero()
    {
        // Arrange
        var pagedResult = new PagedResult<object>
        {
            TotalCount = 100,
            PageSize = 0
        };

        // Act & Assert
        pagedResult.TotalPages.Should().Be(0);
    }

    [Theory]
    [InlineData(1, 3, false)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, true)]
    public void HasPreviousPage_ShouldReturnCorrectValue(int page, int totalPages, bool expectedHasPrevious)
    {
        // Arrange
        var pagedResult = new PagedResult<object>
        {
            Page = page,
            TotalCount = totalPages * 10,
            PageSize = 10
        };

        // Act & Assert
        pagedResult.HasPreviousPage.Should().Be(expectedHasPrevious);
    }

    [Theory]
    [InlineData(1, 3, true)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, false)]
    public void HasNextPage_ShouldReturnCorrectValue(int page, int totalPages, bool expectedHasNext)
    {
        // Arrange
        var pagedResult = new PagedResult<object>
        {
            Page = page,
            TotalCount = totalPages * 10,
            PageSize = 10
        };

        // Act & Assert
        pagedResult.HasNextPage.Should().Be(expectedHasNext);
    }

    [Fact]
    public void Empty_ShouldReturnEmptyPagedResult()
    {
        // Act
        var result = PagedResult<string>.Empty(1, 10);

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalPages.Should().Be(0);
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public void Items_ShouldDefaultToEmptyEnumerable()
    {
        // Arrange
        var pagedResult = new PagedResult<object>();

        // Act & Assert
        pagedResult.Items.Should().NotBeNull();
        pagedResult.Items.Should().BeEmpty();
    }
}
