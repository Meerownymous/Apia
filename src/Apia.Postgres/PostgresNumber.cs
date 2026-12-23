using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>The number that a statement in SQL reads from the given rows, anew each time it is asked for.</summary>
public sealed class PostgresNumber(
    IDocumentStore documents,
    IRows rows,
    Func<string, string> sourceAsStatement,
    params NpgsqlParameter[] parameters
) : INumber
{
    public async Task<int> Value()
    {
        await using var command = new NpgsqlCommand();
        command.CommandText = sourceAsStatement(
            await rows.Source(command.Parameters)
        );
        // A parameter belongs to one command, so each reading takes copies.
        foreach (var parameter in parameters)
            command.Parameters.Add(
                parameter.Clone()
            );
        // The source may take a connection from the pool, so this one opens after it.
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        command.Connection = connection;
        await using var numbers = await command.ExecuteReaderAsync();
        await numbers.ReadAsync();
        return numbers.GetInt32(0);
    }
}
