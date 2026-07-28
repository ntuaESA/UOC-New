using Dapper;
using NTUA.UOC.Application.Common;
using NTUA.UOC.Application.Outages;
using NTUA.UOC.Infrastructure.Data;

namespace NTUA.UOC.Infrastructure.Outages;

internal sealed class SqlOutageQueryService(SqlConnectionFactory connections) : IOutageQueryService
{
    private const string Sql = """
        SELECT COUNT_BIG(*)
        FROM dbo.MomentaryOutage AS outage
        LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
        LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
        WHERE (@StartDate IS NULL OR outage.EventDateTime >= @StartDate)
          AND (@EndDateExclusive IS NULL OR outage.EventDateTime < @EndDateExclusive)
          AND (@DistrictId IS NULL OR outage.DistrictCode = @DistrictId)
          AND (@FeederId IS NULL OR outage.SubStation = @FeederId)
          AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%');

        IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
            SELECT
                outage.ID AS Id,
                outage.EventDateTime,
                outage.StartTime,
                district.DistrictName AS District,
                feeder.FeederName AS Feeder,
                outage.Location,
                CAST(NULL AS nvarchar(50)) AS FuseSize,
                outage.CauseofOutage AS Cause,
                outage.WeatherCondition,
                CAST(NULL AS nvarchar(256)) AS EmployeeUser,
                outage.Comment
            FROM dbo.MomentaryOutage AS outage
            LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
            LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
            WHERE (@StartDate IS NULL OR outage.EventDateTime >= @StartDate)
              AND (@EndDateExclusive IS NULL OR outage.EventDateTime < @EndDateExclusive)
              AND (@DistrictId IS NULL OR outage.DistrictCode = @DistrictId)
              AND (@FeederId IS NULL OR outage.SubStation = @FeederId)
              AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
            ORDER BY outage.EventDateTime DESC, outage.StartTime DESC, outage.ID DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NOT NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
            SELECT
                outage.ID AS Id,
                outage.EventDateTime,
                outage.StartTime,
                district.DistrictName AS District,
                feeder.FeederName AS Feeder,
                outage.Location,
                outage.FuseSize,
                outage.CauseofOutage AS Cause,
                outage.WeatherCondition,
                CAST(NULL AS nvarchar(256)) AS EmployeeUser,
                outage.Comment
            FROM dbo.MomentaryOutage AS outage
            LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
            LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
            WHERE (@StartDate IS NULL OR outage.EventDateTime >= @StartDate)
              AND (@EndDateExclusive IS NULL OR outage.EventDateTime < @EndDateExclusive)
              AND (@DistrictId IS NULL OR outage.DistrictCode = @DistrictId)
              AND (@FeederId IS NULL OR outage.SubStation = @FeederId)
              AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
            ORDER BY outage.EventDateTime DESC, outage.StartTime DESC, outage.ID DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NOT NULL
            SELECT
                outage.ID AS Id,
                outage.EventDateTime,
                outage.StartTime,
                district.DistrictName AS District,
                feeder.FeederName AS Feeder,
                outage.Location,
                CAST(NULL AS nvarchar(50)) AS FuseSize,
                outage.CauseofOutage AS Cause,
                outage.WeatherCondition,
                outage.EmployeeUser,
                outage.Comment
            FROM dbo.MomentaryOutage AS outage
            LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
            LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
            WHERE (@StartDate IS NULL OR outage.EventDateTime >= @StartDate)
              AND (@EndDateExclusive IS NULL OR outage.EventDateTime < @EndDateExclusive)
              AND (@DistrictId IS NULL OR outage.DistrictCode = @DistrictId)
              AND (@FeederId IS NULL OR outage.SubStation = @FeederId)
              AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
            ORDER BY outage.EventDateTime DESC, outage.StartTime DESC, outage.ID DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE
            SELECT
                outage.ID AS Id,
                outage.EventDateTime,
                outage.StartTime,
                district.DistrictName AS District,
                feeder.FeederName AS Feeder,
                outage.Location,
                outage.FuseSize,
                outage.CauseofOutage AS Cause,
                outage.WeatherCondition,
                outage.EmployeeUser,
                outage.Comment
            FROM dbo.MomentaryOutage AS outage
            LEFT JOIN dbo.Districts AS district ON district.ID = outage.DistrictCode
            LEFT JOIN dbo.Feeders AS feeder ON feeder.ID = outage.SubStation
            WHERE (@StartDate IS NULL OR outage.EventDateTime >= @StartDate)
              AND (@EndDateExclusive IS NULL OR outage.EventDateTime < @EndDateExclusive)
              AND (@DistrictId IS NULL OR outage.DistrictCode = @DistrictId)
              AND (@FeederId IS NULL OR outage.SubStation = @FeederId)
              AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
            ORDER BY outage.EventDateTime DESC, outage.StartTime DESC, outage.ID DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
        """;

    public async Task<PagedResult<OutageListItem>> SearchAsync(
        int? districtId,
        int? feederId,
        string? location,
        DateTime? startDate,
        DateTime? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Paging.NormalizePage(page);
        var normalizedPageSize = Paging.NormalizePageSize(pageSize);
        var normalizedStartDate = startDate?.Date;
        var normalizedEndDate = (endDate ?? startDate)?.Date;
        var parameters = new
        {
            DistrictId = districtId,
            FeederId = feederId,
            Location = (location ?? string.Empty).Trim(),
            StartDate = normalizedStartDate,
            EndDateExclusive = normalizedEndDate?.AddDays(1),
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

