using System.Data;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Marten;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>Counted reads of a Marten store, each in a transaction of its own.</summary>
// So the entities and their commit count come from the same state.
public sealed class PostgresCountedReads(
    IDocumentStore documents, Func<IDocumentSession, IStores> sessionAsStores, ICountTable table
)
    : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities) =>
        EntitiesInTransaction(documents, sessionAsStores, table, entities);

    /// <summary>The entities, read in one transaction with their commit count.</summary>
    private static async IAsyncEnumerable<T> EntitiesInTransaction<T>(
        IDocumentStore documents,
        Func<IDocumentSession, IStores> sessionAsStores,
        ICountTable table,
        Func<long, IStore<T>, IAsyncEnumerable<T>> entities
    )
    {
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // Two connections may go to two replicas with different states, so the count and the entities are read in one
        // transaction.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await using var session = documents.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        await foreach (var entity in
            entities(
                await table.Count<T>(session),
                sessionAsStores(session)
                    .Store<T>()
            )
        )
            yield return entity;
    }
}
