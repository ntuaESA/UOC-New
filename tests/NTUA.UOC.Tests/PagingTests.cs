using NTUA.UOC.Application.Common;
using Xunit;

namespace NTUA.UOC.Tests;

public sealed class PagingTests
{
    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(4, 4)]
    public void NormalizePage_enforces_one_based_pages(int input, int expected)
    {
        Assert.Equal(expected, Paging.NormalizePage(input));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(25, 25)]
    [InlineData(500, 100)]
    public void NormalizePageSize_enforces_limits(int input, int expected)
    {
        Assert.Equal(expected, Paging.NormalizePageSize(input));
    }

    [Fact]
    public void PagedResult_calculates_partial_final_page()
    {
        var result = new PagedResult<int>([], 1, 25, 51);
        Assert.Equal(3, result.TotalPages);
    }
}
