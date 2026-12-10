using System.Data;
using System.Data.Common;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit in one serializable transaction: the reads are asked in the batch of the writes, and one that has moved
/// makes the outcome Stale, as a question does whose types were written since; a transaction the database refuses throws.
/// </summary>
public sealed class PostgresCommit(
    IDocumentStore store, IIdentities identities, ITargetedStores<IDocumentSession> stores
)
    : CommitEnvelope(async staged =>
    {
        await CreateTables(store, identities, stores, staged);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // The transaction is opened here, so whatever Marten writes lands only when it is committed here.
        await using var transaction = await (
            staged.Questions().Count == 0
                ? SerializableTransaction(connection)
                : RowReadingTransaction(connection)
        );
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        var outcome = await new TypeVersioningCommit(
            new PostgresStores(session, identities, stores),
            VERSIONS_PER_TYPE
        )
            .Outcome(staged);
        // A stale outcome leaves the transaction uncommitted, and disposing it drops whatever the stores queued.
        return await outcome.Match(
            committed => PublishedOutcome(session, transaction, committed),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale)
        );

    })
{
    /// <summary>
    /// The type versions each type has. Every commit writes one of them, so two commits that run at once meet in one
    /// of 64 cases. Every memory over one database counts on the same number.
    /// </summary>
    private const int VERSIONS_PER_TYPE = 64;

    /// <summary>A serializable transaction of the connection.</summary>
    private static async Task<NpgsqlTransaction> SerializableTransaction(NpgsqlConnection connection) => await
        connection.BeginTransactionAsync(IsolationLevel.Serializable);

    /// <summary>
    /// A serializable transaction of the connection that reads single rows by their index. Postgres refuses a
    /// transaction that read a table as a whole once another one wrote any row of it.
    /// </summary>
    private static async Task<NpgsqlTransaction> RowReadingTransaction(NpgsqlConnection connection)
    {
        var transaction = await SerializableTransaction(connection);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "set local enable_seqscan = off";
        await command.ExecuteNonQueryAsync();
        return transaction;
    }

    /// <summary>
    /// Creates the document tables of these changes, and the one of the type versions, ahead of opening the
    /// transaction: Marten creates a table on a connection of its own, and transactions may hold every connection of
    /// a narrow pool.
    /// </summary>
    private static async Task CreateTables(
        IDocumentStore store,
        IIdentities identities,
        ITargetedStores<IDocumentSession> stores,
        IStagings staged
    )
    {
        var documents = new HashSet<Type> { typeof(TypeVersion) };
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
    private static async Task<OneOf<Committed, Stale>> PublishedOutcome(
        IDocumentSession session, DbTransaction transaction, Committed committed
    )
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            await session.SaveChangesAsync();
            outcome = committed;
        }
        catch (Exception refused) when (MovedReads(refused)
            .Any()
        )
        {
            outcome = new Stale(
                MovedReads(refused)
                    .ToList()
            );
        }
        await outcome.Match(_ => transaction.CommitAsync(), _ => Task.CompletedTask);
        return outcome;
    }

    /// <summary>The moved reads the exception and every exception it wraps name.</summary>
    private static IEnumerable<Changed> MovedReads(Exception thrown) =>
        (thrown.Data[typeof(Changed)] as IReadOnlyCollection<Changed> ?? Array.Empty<Changed>())
            .Concat(
                WrappedExceptions(thrown)
                    .SelectMany(MovedReads)
            );

    private static IEnumerable<Exception> WrappedExceptions(Exception thrown) =>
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
