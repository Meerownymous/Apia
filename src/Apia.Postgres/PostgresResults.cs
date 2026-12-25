using Marten;
using Npgsql;

// Marten accepts only notnull types. The warning is turned off here, so the library above does not need this
// constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The results that an SQL statement selects from the given rows, read again each time.</summary>
public sealed class PostgresResults<T>(
    IDocumentStore documents,
    IReadOnlyList<IRows> rows,
    Func<IReadOnlyList<string>, string> sourcesAsStatement,
    Func<NpgsqlDataReader, Task<T>> rowAsResult,
    IReadOnlyList<NpgsqlParameter> parameters
) : IAsyncEnumerable<T>
{
    /// <summary>The entities that an SQL statement selects from the rows of two kinds of entity.</summary>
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
        // A parameter can belong to only one command, so each read makes copies.
        foreach (var parameter in parameters)
            command.Parameters.Add(
                parameter.Clone()
            );
        // The rows may need a connection while they become SQL, so this one opens after that.
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        command.Connection = connection;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            yield return await rowAsResult(reader);
    }
}
