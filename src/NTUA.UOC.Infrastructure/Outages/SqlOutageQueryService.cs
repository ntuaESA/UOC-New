using Dapper;
using NTUA.UOC.Application.Common;
using NTUA.UOC.Application.Outages;
using NTUA.UOC.Infrastructure.Data;

namespace NTUA.UOC.Infrastructure.Outages;

internal sealed class SqlOutageQueryService(SqlConnectionFactory connections) : IOutageQueryService
{
    private const string Sql = """
        DECLARE @Pattern nvarchar(260) = '%' + @Search + '%';

        SELECT COUNT_BIG(*)
        FROM dbo.MomentaryOutage AS outage
        LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
        LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
        WHERE @Search = ''
           OR district.DistrictName LIKE @Pattern
           OR feeder.FeederName LIKE @Pattern
           OR outage.Location LIKE @Pattern
           OR outage.CauseofOutage LIKE @Pattern
           OR outage.Comment LIKE @Pattern;

        SELECT
            outage.ID AS Id,
            outage.EventDateTime,
            outage.StartTime,
            district.DistrictName AS District,
            feeder.FeederName AS Feeder,
            outage.Location,
            outage.CauseofOutage AS Cause,
            outage.WeatherCondition,
            outage.Comment
        FROM dbo.MomentaryOutage AS outage
        LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
        LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
        WHERE @Search = ''
           OR district.DistrictName LIKE @Pattern
           OR feeder.FeederName LIKE @Pattern
           OR outage.Location LIKE @Pattern
           OR outage.CauseofOutage LIKE @Pattern
           OR outage.Comment LIKE @Pattern
        ORDER BY outage.EventDateTime DESC, outage.StartTime DESC, outage.ID DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        """;

    public async Task<PagedResult<OutageListItem>> SearchAsync(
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

        await using var connection = connections.CreateMomentaryOutage();
        using var results = await connection.QueryMultipleAsync(
            new CommandDefinition(Sql, parameters, cancellationToken: cancellationToken));
        var count = await results.ReadSingleAsync<long>();
        var items = (await results.ReadAsync<OutageListItem>()).AsList();
        return new PagedResult<OutageListItem>(items, normalizedPage, normalizedPageSize, count);
    }
}

