using Dapper;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Infrastructure.Data;

namespace NTUA.UOC.Infrastructure.Operations;

internal sealed class SqlDashboardService(SqlConnectionFactory connections) : IDashboardService
{
    private const string Sql = """
        SELECT
            (SELECT COUNT_BIG(*) FROM dbo.MomentaryOutage WHERE EventDateTime >= DATEADD(day, -30, GETDATE())) AS RecentOutages,
            (SELECT COUNT_BIG(*) FROM dbo.NTUA_EmployeePhoneNumber WHERE EmploymentStatus = 1) AS ActiveEmployees,
            (SELECT COUNT_BIG(*) FROM dbo.Feeders) AS Feeders,
            (SELECT COUNT_BIG(*) FROM dbo.Logbook WHERE EventDate >= DATEADD(day, -7, GETDATE())) AS RecentLogbookEntries;
        """;

    public async Task<DashboardSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = connections.Create();
        return await connection.QuerySingleAsync<DashboardSnapshot>(
            new CommandDefinition(Sql, cancellationToken: cancellationToken));
    }
}

