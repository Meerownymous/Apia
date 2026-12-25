using Npgsql;

namespace Apia.Tests.Counting;

/// <summary>The number that an SQL statement reads from the database.</summary>
public sealed class StatementCount(NpgsqlDataSource database, string statement) : ICount
{
    public async Task<long> Number()
    {
        await using var command = database.CreateCommand(statement);
        return Convert.ToInt64(
            await command.ExecuteScalarAsync()
        );
    }
}
