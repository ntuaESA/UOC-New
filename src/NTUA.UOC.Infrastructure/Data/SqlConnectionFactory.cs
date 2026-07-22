using Microsoft.Data.SqlClient;

namespace NTUA.UOC.Infrastructure.Data;

internal sealed class SqlConnectionFactory(string connectionString)
{
    public SqlConnection Create()
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The UOC database is not configured. Set ConnectionStrings:UocDatabase using an approved secret provider.");
        }

        return new SqlConnection(connectionString);
    }
}

