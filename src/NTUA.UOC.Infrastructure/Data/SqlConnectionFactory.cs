using Microsoft.Data.SqlClient;

namespace NTUA.UOC.Infrastructure.Data;

internal sealed class SqlConnectionFactory(
    string uocConnectionString,
    string momentaryOutageConnectionString)
{
    public SqlConnection CreateUoc() => Create(
        uocConnectionString,
        "UOC",
        "ConnectionStrings:UocDatabase");

    public SqlConnection CreateMomentaryOutage() => Create(
        momentaryOutageConnectionString,
        "Momentary Outage",
        "ConnectionStrings:MomentaryOutageDatabase");

    private static SqlConnection Create(
        string connectionString,
        string databaseLabel,
        string configurationKey)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"The {databaseLabel} database is not configured. Set {configurationKey} using an approved secret provider.");
        }

        return new SqlConnection(connectionString);
    }
}

