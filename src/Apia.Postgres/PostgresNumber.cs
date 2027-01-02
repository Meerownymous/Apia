using Apia.Scalar;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>Number that an SQL statement computes from rows, read again each time.</summary>
public sealed class PostgresNumber(
    IDocumentStore documents,
    IRows rows,
    Func<string, string> sourceAsStatement,
    params NpgsqlParameter[] parameters
) : ScalarEnvelope<Task<int>>(async () => await
    new PostgresResults<int>(
        documents,
        [rows],
        sources => sourceAsStatement(sources[0]),
        row =>
            Task.FromResult(row.GetInt32(0)),
        parameters
    ).FirstAsync()
);
