using Dapper;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Infrastructure.Data;

namespace NTUA.UOC.Infrastructure.Operations;

internal sealed class SqlDashboardService(SqlConnectionFactory connections) : IDashboardService
{
    private const string UocSql = """
        SELECT
            (SELECT COUNT_BIG(*) FROM dbo.NTUA_EmployeePhoneNumber WHERE EmploymentStatus = 1) AS ActiveEmployees,
            (SELECT COUNT_BIG(*) FROM dbo.Logbook WHERE EventDate >= DATEADD(day, -7, GETDATE())) AS RecentLogbookEntries;
        """;

    private const string OutageSql = """
        SELECT
            (SELECT COUNT_BIG(*) FROM dbo.MomentaryOutage WHERE EventDateTime >= DATEADD(day, -30, GETDATE())) AS RecentOutages,
            (SELECT COUNT_BIG(*) FROM dbo.Feeders) AS Feeders;
        """;

    public async Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await using var uocConnection = connections.CreateUoc();
        var uocCounts = await uocConnection.QuerySingleAsync<UocDashboardCounts>(
            new CommandDefinition(UocSql, cancellationToken: cancellationToken));

        await using var outageConnection = connections.CreateMomentaryOutage();
        var outageCounts = await outageConnection.QuerySingleAsync<OutageDashboardCounts>(
            new CommandDefinition(OutageSql, cancellationToken: cancellationToken));

        return new DashboardSnapshot(
            outageCounts.RecentOutages,
            uocCounts.ActiveEmployees,
            outageCounts.Feeders,
            uocCounts.RecentLogbookEntries);
    }

    private sealed record UocDashboardCounts(long ActiveEmployees, long RecentLogbookEntries);

    private sealed record OutageDashboardCounts(long RecentOutages, long Feeders);
}

