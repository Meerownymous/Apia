using System.Data;
using System.Data.Common;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit in one serializable transaction: the reads are asked in the batch of the writes, and one that has moved
/// makes the outcome Stale; a transaction the database refuses throws.
/// </summary>
public sealed class PostgresCommit(
    IDocumentStore store, IIdentities identities, ITargetedStores<IDocumentSession> stores
)
    : CommitEnvelope(async staged =>
    {
        await Furnish(store, identities, stores, staged);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // The transaction is opened here, so whatever Marten writes lands only when it is committed here.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        var outcome = await new StoreCommit(
            new PostgresStores(session, identities, stores)
        )
            .Outcome(staged);
        // A stale outcome leaves the transaction uncommitted, and disposing it drops whatever the stores queued.
        return await outcome.Match(
            committed => Published(session, transaction, committed),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale)
        );

    })
{
    /// <summary>
    /// Creates the document tables of these changes ahead of opening the transaction: Marten creates a table on a
    /// connection of its own, and transactions may hold every connection of a narrow pool.
    /// </summary>
    private static async Task Furnish(
        IDocumentStore store,
        IIdentities identities,
        ITargetedStores<IDocumentSession> stores,
        IStagings staged
    )
    {
        var documents = new HashSet<Type>();
        await using var session = store.LightweightSession();
        // Asking for the changes notes each document type. Naming them throws for an entity no id can be read
        // from, ahead of anything Marten would say about its type.
        staged.Changes(
            new PostgresStores(
                session,
                identities,
                new TypeNotingTargetedStores(stores, documents)
            )
        )
            .Writes();
        foreach (var document in documents)
            await store.Storage.Database.EnsureStorageExistsAsync(document);
    }

    /// <summary>
    /// Committed once what the stores queued has gone out as one batch and the transaction has committed, or
    /// Stale naming every read the batch found moved.
    /// </summary>
    private static async Task<OneOf<Committed, Stale>> Published(
        IDocumentSession session, DbTransaction transaction, Committed committed
    )
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            await session.SaveChangesAsync();
            outcome = committed;
        }
        catch (Exception refused) when (Named(refused)
            .Any()
        )
        {
            outcome = new Stale(
                Named(refused)
                    .ToList()
            );
        }
        await outcome.Match(_ => transaction.CommitAsync(), _ => Task.CompletedTask);
        return outcome;
    }

    /// <summary>The moved reads the exception and every exception it wraps name.</summary>
    private static IEnumerable<Changed> Named(Exception thrown) =>
        (thrown.Data[typeof(Changed)] as IReadOnlyCollection<Changed> ?? Array.Empty<Changed>())
            .Concat(
                Wrapped(thrown)
                    .SelectMany(Named)
            );

    private static IEnumerable<Exception> Wrapped(Exception thrown) =>
        thrown switch
        {
            AggregateException many => many.InnerExceptions,
            { InnerException: { } one } => new[] { one },
            _ => Array.Empty<Exception>()
        };

    /// <summary>The given stores, noting every type they hold none for.</summary>
    private sealed class TypeNotingTargetedStores(ITargetedStores<IDocumentSession> inner, ICollection<Type> documents)
        : ITargetedStores<IDocumentSession>
    {
        public OneOf<IStore<T>, None> Store<T>(IDocumentSession session) =>
            inner.Store<T>(session)
                .Match(
                    OneOf<IStore<T>, None>.FromT0,
                    none =>
                    {
                        documents.Add(typeof(T));
                        return none;
                    }
                );
    }
}
