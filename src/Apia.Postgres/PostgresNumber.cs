using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>The number that an SQL statement computes from the given rows, read again each time.</summary>
public sealed class PostgresNumber(
    IDocumentStore documents,
    IRows rows,
    Func<string, string> sourceAsStatement,
    params NpgsqlParameter[] parameters
) : INumber
{
    public async Task<int> Value() => await
        new PostgresResults<int>(
            documents,
            [rows],
            sources => sourceAsStatement(sources[0]),
            row =>
                Task.FromResult(
                    row.GetInt32(0)
                ),
            parameters
        ).FirstAsync();
}
