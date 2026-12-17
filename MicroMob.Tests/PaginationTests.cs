using FluentAssertions;
using MicroMob.Core.Models;

namespace MicroMob.Tests;

public class PaginationTests
{
    [Fact]
    public void PaginationRequest_UsesDefaultsWhenConstructedWithoutArguments()
    {
        var request = new PaginationRequest();

        request.Page.Should().Be(PaginationRequest.DefaultPage);
        request.PageSize.Should().Be(PaginationRequest.DefaultPageSize);
        request.Skip.Should().Be(0);
    }

    [Theory]
    [InlineData(0, 0, 1, 10, 0)]
    [InlineData(-5, -2, 1, 10, 0)]
    [InlineData(3, 20, 3, 20, 40)]
    [InlineData(2, 500, 2, 100, 100)]
    public void PaginationRequest_SanitizesInvalidValuesAndComputesSkip(
        int page,
        int pageSize,
        int expectedPage,
        int expectedPageSize,
        int expectedSkip)
    {
        var request = new PaginationRequest(page, pageSize);

        request.Page.Should().Be(expectedPage);
        request.PageSize.Should().Be(expectedPageSize);
        request.Skip.Should().Be(expectedSkip);
    }

    [Fact]
    public void PaginationRequest_SanitizesValuesAssignedThroughInitAndWith()
    {
        var request = new PaginationRequest { Page = -1, PageSize = 999 };
        var updated = request with { Page = 0, PageSize = 0 };

        request.Page.Should().Be(1);
        request.PageSize.Should().Be(PaginationRequest.MaxPageSize);
        updated.Page.Should().Be(1);
        updated.PageSize.Should().Be(PaginationRequest.DefaultPageSize);
    }

    [Fact]
    public void PaginationResponse_HandlesEmptyCollectionCorrectly()
    {
        var response = new PaginationResponse<string>([], 1, 10, 0);

        response.TotalCount.Should().Be(0);
        response.TotalPages.Should().Be(0);
        response.HasPrevious.Should().BeFalse();
        response.HasNext.Should().BeFalse();
    }

    [Theory]
    [InlineData(1, 10, 25, 3, false, true)]
    [InlineData(2, 10, 25, 3, true, true)]
    [InlineData(3, 10, 25, 3, true, false)]
    [InlineData(1, 10, 20, 2, false, true)]
    [InlineData(2, 10, 20, 2, true, false)]
    public void PaginationResponse_ComputesTotalPagesAndNavigationFlags(
        int page,
        int pageSize,
        int totalCount,
        int expectedTotalPages,
        bool expectedHasPrevious,
        bool expectedHasNext)
    {
        var response = new PaginationResponse<string>(["a"], page, pageSize, totalCount);

        response.TotalPages.Should().Be(expectedTotalPages);
        response.HasPrevious.Should().Be(expectedHasPrevious);
        response.HasNext.Should().Be(expectedHasNext);
    }
}
