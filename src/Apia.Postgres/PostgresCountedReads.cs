using System.Data;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Marten;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>
/// Reads of the entities of a Marten store, each in a transaction of its own that reads them and their commit count at
/// one state.
/// </summary>
public sealed class PostgresCountedReads(
    IDocumentStore documents, Func<IDocumentSession, IStores> sessionAsStores, ICountTable table
)
    : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStore<T>, IAsyncEnumerable<T>> entities) =>
        EntitiesInTransaction(documents, sessionAsStores, table, entities);

    /// <summary>The entities the store reads beside their commit count, in one transaction that closes behind them.</summary>
    private static async IAsyncEnumerable<T> EntitiesInTransaction<T>(
        IDocumentStore documents,
        Func<IDocumentSession, IStores> sessionAsStores,
        ICountTable table,
        Func<long, IStore<T>, IAsyncEnumerable<T>> entities
    )
    {
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // Two connections of a pool of replicas may see two states, so the count and the reads share one transaction.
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
