using Dapper;
using NTUA.UOC.Application.Common;
using NTUA.UOC.Application.PhoneBook;
using NTUA.UOC.Infrastructure.Data;

namespace NTUA.UOC.Infrastructure.PhoneBook;

internal sealed class SqlEmployeeDirectoryService(SqlConnectionFactory connections) : IEmployeeDirectoryService
{
    private const string Sql = """
        DECLARE @Pattern nvarchar(260) = '%' + @Search + '%';

        SELECT COUNT_BIG(*)
        FROM dbo.NTUA_EmployeePhoneNumber
        WHERE @Search = ''
           OR FirstName LIKE @Pattern
           OR LastName LIKE @Pattern
           OR District LIKE @Pattern
           OR Department LIKE @Pattern
           OR Title LIKE @Pattern
           OR CONVERT(varchar(20), EmployeeID) LIKE @Pattern
           OR CONVERT(varchar(20), RadioCallNumber) LIKE @Pattern;

        SELECT
            EmployeeID AS EmployeeId,
            FirstName,
            LastName,
            RadioCallNumber,
            Phone_Primary AS PrimaryPhone,
            Phone_Secondary AS SecondaryPhone,
            Phone_Other AS OtherPhone,
            EmploymentStatus,
            District,
            Department,
            Title
        FROM dbo.NTUA_EmployeePhoneNumber
        WHERE @Search = ''
           OR FirstName LIKE @Pattern
           OR LastName LIKE @Pattern
           OR District LIKE @Pattern
           OR Department LIKE @Pattern
           OR Title LIKE @Pattern
           OR CONVERT(varchar(20), EmployeeID) LIKE @Pattern
           OR CONVERT(varchar(20), RadioCallNumber) LIKE @Pattern
        ORDER BY EmploymentStatus DESC, RadioCallNumber, LastName, FirstName
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        """;

    public async Task<PagedResult<EmployeeDirectoryItem>> SearchAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Paging.NormalizePage(page);
        var normalizedPageSize = Paging.NormalizePageSize(pageSize);
        var parameters = new
        {
            Search = Paging.NormalizeSearch(search),
            Offset = (normalizedPage - 1) * normalizedPageSize,
            PageSize = normalizedPageSize
        };

        await using var connection = connections.CreateUoc();
        using var results = await connection.QueryMultipleAsync(
            new CommandDefinition(Sql, parameters, cancellationToken: cancellationToken));
        var count = await results.ReadSingleAsync<long>();
        var items = (await results.ReadAsync<EmployeeDirectoryItem>()).AsList();
        return new PagedResult<EmployeeDirectoryItem>(items, normalizedPage, normalizedPageSize, count);
    }
}

