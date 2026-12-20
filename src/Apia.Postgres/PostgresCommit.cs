using System.Data;
using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using Marten.Storage;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit in one serializable transaction of the given document store, which reads by key; a transaction the database
/// refuses throws.
/// </summary>
public sealed class PostgresCommit(
    IDocumentStore store,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    IBlueprint blueprint,
    ICountTable table
)
    : CommitEnvelope(async staged =>
    {
        // Marten creates a table on a connection of its own, and transactions may hold every connection of a narrow pool.
        await CreateTables(store, identities, changeStagingStores, staged);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        var addedStores = new List<Type>();
        OneOf<Committed, Stale> published;
        try
        {
            published = await Published(
                store,
                connection,
                identities,
                new PresenceNotingStagingStores(changeStagingStores, addedStores),
                blueprint,
                table,
                staged
            );
        }
        finally
        {
            // A pool may hand its connections on unreset, and an added store may leave settings behind on this one.
            if (addedStores.Count > 0 && connection.State == ConnectionState.Open)
                await Reset(connection);
        }
        return published;
    })
{
    /// <summary>The commands that put a session back as it was opened, those that Npgsql sends ahead of a reuse.</summary>
    private const string SESSION_RESET =
        "set session authorization default; reset all; close all; unlisten *; select pg_advisory_unlock_all(); "
        + "discard sequences; discard temp";

    /// <summary>
    /// The outcome of the staged changes, written in one serializable transaction on the connection.
    /// </summary>
    private static async Task<OneOf<Committed, Stale>> Published(
        IDocumentStore store,
        NpgsqlConnection connection,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint,
        ICountTable table,
        IStagings staged
    )
    {
        // The transaction is opened here, so whatever Marten writes lands only when it is committed here.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        // A scan of a table takes a predicate lock on all of it, and every commit that writes there then refuses this
        // one. Read through the keys, the transaction depends on the rows it reads alone.
        session.QueueSqlCommand("set local enable_seqscan = off");
        var stores = new PostgresStores(session, identities, changeStagingStores);
        var counts = new PostgresCommitCounts(session, table);
        // The stores of a seldom written entity queue the raise of its count into the transaction of the commit.
        var outcome = await new StoreCommit(
            blueprint.Imprinted(
                stores,
                new StoreCountedReads(stores, counts),
                counts
            )
        ).Write(staged);
        // A stale outcome leaves the transaction uncommitted, and disposing it drops whatever the stores queued.
        return await outcome.Match(
            committed => Publish(session, connection, transaction, committed),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale)
        );
    }

    /// <summary>Puts the session of the connection back as it was opened.</summary>
    private static async Task Reset(NpgsqlConnection connection)
    {
        await using var reset = new NpgsqlCommand(SESSION_RESET, connection);
        await reset.ExecuteNonQueryAsync();
    }

    /// <summary>Creates the tables of the staged documents and of every document the Marten store maps.</summary>
    private static async Task CreateTables(
        IDocumentStore store,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IStagings staged
    )
    {
        // Marten looks up a table for StorageFeatures too, where an operation is about no entity.
        var documents = new HashSet<Type>(
            store.Options.AllKnownDocumentTypes()
                .Select(mapped => mapped.DocumentType)
        ) { typeof(StorageFeatures) };
        await using var session = store.LightweightSession();
        // Asking for the changes notes each kind of document. Naming them throws for an entity no id can be read
        // from, ahead of anything Marten would say about it.
        staged.Changes(
            new PostgresStores(
                session,
                identities,
                new AbsenceNotingStagingStores(changeStagingStores, documents)
            )
        ).Writes();
        foreach (var document in documents)
            await store.Storage.Database.EnsureStorageExistsAsync(document);
    }

    /// <summary>
    /// Publishes the session: Committed where the transaction goes through, Stale with each moved read that refuses it.
    /// </summary>
    private static async Task<OneOf<Committed, Stale>> Publish(
        IDocumentSession session, NpgsqlConnection connection, NpgsqlTransaction transaction, Committed committed
    )
    {
        OneOf<Committed, Stale> outcome;
        // Where Marten has a say after the batch, the transaction waits for it and takes a round trip more.
        var commitsInBatch = new IsDecidedByDatabase(session)
            .Holds();
        var writesInBulk = session.PendingChanges.Operations()
            // Marten tells its operations apart by their class alone.
#pragma warning disable STRICT1022
            .Any(operation => operation is ChunkUpsertOperation);
#pragma warning restore STRICT1022
        // Marten repeats a batch that failed with a deadlock inside the transaction the deadlock has aborted, and throws
        // what comes of that.
        session.QueueOperation(
            commitsInBatch ? new BatchCommittingTransformOperation() : new DeadlockTransformOperation()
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
            await transaction.DisposeAsync();
            // A batch in bulk may fail between two rows of one statement, and so may one of an added store.
            if (!commitsInBatch || writesInBulk)
                Forget(connection);
            throw;
        }
        await outcome.Match(
            _ => commitsInBatch ? Task.CompletedTask : transaction.CommitAsync(),
            _ => Task.CompletedTask
        );
        return outcome;
    }

    /// <summary>Lets the connection forget every statement it has prepared.</summary>
    private static void Forget(NpgsqlConnection connection)
    {
        // Npgsql goes on to count the later statements of a batch as prepared where it fails between two rows, and a
        // pooled connection keeps the error.
        if (connection.State == ConnectionState.Open && !Multiplexes(connection))
            connection.UnprepareAll();
    }

    /// <summary>Whether the connection shares its physical ones with others, as Npgsql's multiplexing has it.</summary>
    private static bool Multiplexes(NpgsqlConnection connection) =>
        new NpgsqlConnectionStringBuilder(connection.ConnectionString).Multiplexing;

    /// <summary>The moved reads the exception and every exception it wraps name.</summary>
    private static IEnumerable<Changed> MovedReads(Exception exception) =>
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        (exception.Data[typeof(Changed)] is IReadOnlyCollection<Changed> movedReads ? movedReads : Array.Empty<Changed>())
#pragma warning restore STRICT1022
            .Concat(
                WrappedExceptions(exception)
                    .SelectMany(MovedReads)
            );

    private static IEnumerable<Exception> WrappedExceptions(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception switch
        {
            AggregateException many => many.InnerExceptions,
            { InnerException: { } one } => new[] { one },
            _ => Array.Empty<Exception>()
        };
#pragma warning restore STRICT1022

    /// <summary>The given change staging stores, noting every entity they hold a store for.</summary>
    private sealed class PresenceNotingStagingStores(IChangeStagingStores<IDocumentSession> inner, ICollection<Type> documents)
        : IChangeStagingStores<IDocumentSession>
    {
        public OneOf<IStore<T>, None> Store<T>(IDocumentSession session) =>
            inner.Store<T>(session)
                .Match(
                    store =>
                    {
                        documents.Add(typeof(T));
                        return OneOf<IStore<T>, None>.FromT0(store);
                    },
                    OneOf<IStore<T>, None>.FromT1
                );
    }

    /// <summary>The given change staging stores, noting every entity they hold none for.</summary>
    private sealed class AbsenceNotingStagingStores(IChangeStagingStores<IDocumentSession> inner, ICollection<Type> documents)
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
