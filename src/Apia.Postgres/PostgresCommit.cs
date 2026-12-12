using System.Data;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using Marten.Storage;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit in one serializable transaction of the given document store; a transaction the database refuses throws.
/// </summary>
public sealed class PostgresCommit(
    IDocumentStore store, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
)
    : CommitEnvelope(async staged =>
    {
        // Marten creates a table on a connection of its own, and transactions may hold every connection of a narrow pool.
        await CreateTables(store, identities, changeStagingStores, staged);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // The transaction is opened here, so whatever Marten writes lands only when it is committed here.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        var outcome = await new StoreCommit(
            new PostgresStores(session, identities, changeStagingStores)
        )
            .Write(staged);
        // A stale outcome leaves the transaction uncommitted, and disposing it drops whatever the stores queued.
        return await outcome.Match(
            committed => Publish(session, connection, transaction, committed),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale)
        );

    })
{
    /// <summary>Creates the document tables of these changes.</summary>
    private static async Task CreateTables(
        IDocumentStore store,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IStagings staged
    )
    {
        // Marten looks up a table for StorageFeatures too, where an operation is about no entity.
        var documents = new HashSet<Type> { typeof(StorageFeatures) };
        await using var session = store.LightweightSession();
        // Asking for the changes notes each kind of document. Naming them throws for an entity no id can be read
        // from, ahead of anything Marten would say about it.
        staged.Changes(
            new PostgresStores(
                session,
                identities,
                new AbsenceNotingChangeStagingStores(changeStagingStores, documents)
            )
        )
            .Writes();
        foreach (var document in documents)
            await store.Storage.Database.EnsureStorageExistsAsync(document);
    }

    /// <summary>Publishes the session: Committed where the transaction goes through, Stale naming each moved read that refuses it.</summary>
    private static async Task<OneOf<Committed, Stale>> Publish(
        IDocumentSession session, NpgsqlConnection connection, NpgsqlTransaction transaction, Committed committed
    )
    {
        OneOf<Committed, Stale> outcome;
        // Marten repeats a batch that failed with a deadlock inside the transaction the deadlock has aborted, and throws
        // what comes of that.
        session.QueueOperation(
            new DeadlockTransformOperation()
        );
        try
        {
            await session.SaveChangesAsync();
            outcome = committed;
        }
        catch (Exception exception) when (MovedReads(exception)
            .Any()
        )
        {
            outcome = new Stale(
                MovedReads(exception)
                    .ToList()
            );
        }
        catch
        {
            await Discard(connection, transaction);
            throw;
        }
        await outcome.Match(_ => transaction.CommitAsync(), _ => Task.CompletedTask);
        return outcome;
    }

    /// <summary>Rolls the transaction back, and lets its connection forget every statement it has prepared.</summary>
    private static async Task Discard(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        if (connection.State == ConnectionState.Open)
        {
            await transaction.RollbackAsync();
            // Npgsql goes on to count a statement as prepared whose batch failed, and a pooled connection keeps the error.
            if (!Multiplexes(connection))
                connection.UnprepareAll();
        }
    }

    /// <summary>Whether the connection shares its physical ones with others, as Npgsql's multiplexing has it.</summary>
    private static bool Multiplexes(NpgsqlConnection connection) =>
        new NpgsqlConnectionStringBuilder(connection.ConnectionString).Multiplexing;

    /// <summary>The moved reads the exception and every exception it wraps name.</summary>
    private static IEnumerable<Changed> MovedReads(Exception exception) =>
        (exception.Data[typeof(Changed)] as IReadOnlyCollection<Changed> ?? Array.Empty<Changed>())
            .Concat(
                WrappedExceptions(exception)
                    .SelectMany(MovedReads)
            );

    private static IEnumerable<Exception> WrappedExceptions(Exception exception) =>
        exception switch
        {
            AggregateException many => many.InnerExceptions,
            { InnerException: { } one } => new[] { one },
            _ => Array.Empty<Exception>()
        };

    /// <summary>The given change staging stores, noting every entity they hold none for.</summary>
    private sealed class AbsenceNotingChangeStagingStores(IChangeStagingStores<IDocumentSession> inner, ICollection<Type> documents)
        : IChangeStagingStores<IDocumentSession>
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
