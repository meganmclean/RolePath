using Microsoft.Data.Sqlite;

namespace RolePath.Api.Tests.Infrastructure;

internal sealed class SqliteTestDatabase : IDisposable
{
    public SqliteConnection Connection { get; }

    public SqliteTestDatabase()
    {
        Connection = new SqliteConnection("Data Source=:memory:");
        Connection.Open();
    }

    public void Dispose()
    {
        Connection.Dispose();
    }
}