using System.Data;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Marten;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>
/// Reads of the entities of a Marten store beside their commit count, each in a transaction of its own, which throw at a
/// raise.
/// </summary>
public sealed class PostgresCountedReads(
    IDocumentStore documents, Func<IDocumentSession, IStores> sessionAsStores, ICountTable table
)
    : ICountedReads
{
    public IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities) =>
        EntitiesInTransaction(documents, sessionAsStores, table, entities);

    public Task Raise<T>() =>
        throw new InvalidOperationException(
            $"The commit count of {typeof(T).Name} was raised past a commit. A commit to Postgres raises it in its own "
            + "transaction: save through a branch and commit it."
        );

    /// <summary>The entities the stores read beside their commit count, in one transaction that closes behind them.</summary>
    private static async IAsyncEnumerable<T> EntitiesInTransaction<T>(
        IDocumentStore documents,
        Func<IDocumentSession, IStores> sessionAsStores,
        ICountTable table,
        Func<long, IStores, IAsyncEnumerable<T>> entities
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
            )
        )
            yield return entity;
    }
}
