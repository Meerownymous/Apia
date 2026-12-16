using Apia.Memory.Store;
using Marten;
using Npgsql;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>Commit counts of a Marten store, read on a connection of their own, which forbid a raise.</summary>
public sealed class RaiseForbiddingCommitCounts(IDocumentStore store) : ICommitCounts
{
    private const string TABLE_NAME = "apia_commit_counts";

    public async Task<long> Count<T>()
    {
        long count;
        try
        {
            // A command of Npgsql's own goes out once, where Marten repeats a failed one three times.
            await using var connection = store.Storage.Database.CreateConnection();
            await connection.OpenAsync();
            await using var query = new NpgsqlCommand(
                $"select coalesce(sum(count), 0)::bigint from {store.Options.DatabaseSchemaName}.{TABLE_NAME} where entity = $1",
                connection
            );
            query.Parameters.Add(
                new NpgsqlParameter { Value = $"{typeof(T)}" }
            );
            count = Convert.ToInt64(
                await query.ExecuteScalarAsync()
            );
        }
        // No commit has made the table yet.
        catch (PostgresException missing) when (missing.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            count = 0;
        }
        return count;
    }

    public Task Raise(IReadOnlyCollection<Type> entities) =>
        throw new InvalidOperationException(
            "The commit counts were raised past a commit. A commit to Postgres raises them in its own transaction."
        );
}
