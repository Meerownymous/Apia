using Apia.Memory.Store;
using Marten;
using Npgsql;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>Commit counts in a table of a Marten session, where a raise queues an upsert into the session.</summary>
public sealed class PostgresCommitCounts(IDocumentSession session) : ICommitCounts
{
    /// <summary>The rows each entity's count is spread over.</summary>
    // Two commits that write one entity at once raise one row together only seldom, so the database seldom refuses one.
    private const int ROWS_PER_ENTITY = 64;

    private const string TABLE_NAME = "apia_commit_counts";

    public async Task<long> Count<T>()
    {
        var query = new NpgsqlCommand($"select coalesce(sum(count), 0)::bigint from {QualifiedTableName()} where entity = @entity");
        query.Parameters.AddWithValue(
            "entity",
            EntityName(typeof(T))
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() ? rows.GetInt64(0) : 0;
    }

    public Task Raise(IReadOnlyCollection<Type> entities)
    {
        // In the order of their names, so two commits raising the same rows wait for each other in one order.
        foreach (var named in
            entities.GroupBy(EntityName)
                .OrderBy(named => named.Key, StringComparer.Ordinal)
        )
            session.QueueSqlCommand(
                $"insert into {QualifiedTableName()} as counted (entity, part, count) values (?, ?, ?) "
                + "on conflict (entity, part) do update set count = counted.count + excluded.count",
                named.Key,
                Random.Shared.Next(ROWS_PER_ENTITY),
                named.LongCount()
            );
        return Task.CompletedTask;
    }

    /// <summary>The name of the table, led by the schema of the session.</summary>
    private string QualifiedTableName() => $"{session.DocumentStore.Options.DatabaseSchemaName}.{TABLE_NAME}";

    /// <summary>The name the table keeps the entity's count under.</summary>
    private static string EntityName(Type entity) => $"{entity}";
}
