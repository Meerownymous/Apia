using Apia.Memory.Store;
using Marten;
using Apia.Memory.Branch.Counts;

namespace Apia.Postgres;

/// <summary>Commit counts in the table of a Marten store, where a raise queues an upsert into the given session.</summary>
public sealed class PostgresCommitCounts(IDocumentSession session) : ICommitCounts
{
    /// <summary>The rows each entity's count is spread over.</summary>
    // Two commits that write one entity at once raise one row together only seldom, so the database seldom refuses one.
    private const int ROWS_PER_ENTITY = 64;

    private const string TABLE_NAME = "apia_commit_counts";

    public Task<long> Count<T>() =>
        new RaiseForbiddingCommitCounts(session.DocumentStore)
            .Count<T>();

    public Task Raise(IReadOnlyCollection<Type> entities)
    {
        // In the order of their names, so two commits raising the same rows wait for each other in one order.
        foreach (var name in
            entities.Select(EntityName)
                .Distinct()
                .Order(StringComparer.Ordinal)
        )
            session.QueueSqlCommand(
                $"insert into {QualifiedTableName()} as counted (entity, part, count) values (?, ?, 1) "
                + "on conflict (entity, part) do update set count = counted.count + 1",
                name,
                Random.Shared.Next(ROWS_PER_ENTITY)
            );
        return Task.CompletedTask;
    }

    /// <summary>The name of the table, led by the schema of the session.</summary>
    private string QualifiedTableName() => $"{session.DocumentStore.Options.DatabaseSchemaName}.{TABLE_NAME}";

    /// <summary>The name the table keeps the entity's count under.</summary>
    private static string EntityName(Type entity) => $"{entity}";
}
