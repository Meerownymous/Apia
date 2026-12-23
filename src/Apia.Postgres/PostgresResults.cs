using Marten;
using Npgsql;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The results that a statement in SQL reads from the given rows, anew each time they are asked for.</summary>
public sealed class PostgresResults<T>(
    IDocumentStore documents,
    IReadOnlyList<IRows> rows,
    Func<IReadOnlyList<string>, string> sourcesAsStatement,
    Func<NpgsqlDataReader, Task<T>> rowAsResult,
    IReadOnlyList<NpgsqlParameter> parameters
) : IAsyncEnumerable<T>
{
    /// <summary>The entities that a statement selects as their data from the given rows of two entities.</summary>
    public PostgresResults(
        IDocumentStore documents,
        IRows firstRows,
        IRows secondRows,
        Func<string, string, string> sourcesAsStatement,
        params NpgsqlParameter[] parameters
    )
        : this(
            documents,
            [firstRows, secondRows],
            sources => sourcesAsStatement(sources[0], sources[1]),
            row =>
                documents.Options.Serializer()
                    .FromJsonAsync<T>(row, 0)
                    .AsTask(),
            parameters
        )
    {
    }

    public async IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        await using var command = new NpgsqlCommand();
        var sources = new List<string>();
        foreach (var entityRows in rows)
            sources.Add(
                await entityRows.Source(command.Parameters)
            );
        command.CommandText = sourcesAsStatement(sources);
        // A parameter belongs to one command, so each reading takes copies.
        foreach (var parameter in parameters)
            command.Parameters.Add(
                parameter.Clone()
            );
        // A source may take a connection from the pool, so this one opens after them.
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        command.Connection = connection;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            yield return await rowAsResult(reader);
    }
}
