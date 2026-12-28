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

/// <summary>Commit in one serializable Postgres transaction.</summary>
// Stale if Postgres refuses it and the moved reads are known, otherwise it throws.
// Commits to other rows do not disturb it.
public sealed class PostgresCommit(
    IDocumentStore store,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    IBlueprint blueprint,
    ICountTable table,
    IColumnValues columnValues
)
    : CommitEnvelope(async staged =>
    {
        // Marten creates a table on a connection of its own, and transactions may use all connections of a small pool.
        // So the tables are created before the transaction starts.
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
                columnValues,
                staged
            );
        }
        finally
        {
            // A pool may reuse a connection without resetting it, and an added store may have changed its settings.
            if (addedStores.Count > 0 && connection.State == ConnectionState.Open)
                await Reset(connection);
        }
        return published;
    })
{
    /// <summary>Commit with column values of its own.</summary>
    public PostgresCommit(
        IDocumentStore store,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint,
        ICountTable table
    )
        : this(store, identities, changeStagingStores, blueprint, table, new CompiledColumnValues())
    {
    }

    /// <summary>Commands that reset a session, the same that Npgsql sends before it reuses a connection.</summary>
    private const string SESSION_RESET =
        "set session authorization default; reset all; close all; unlisten *; select pg_advisory_unlock_all(); "
        + "discard sequences; discard temp";

    /// <summary>Outcome of the staged changes, written in one serializable transaction.</summary>
    private static async Task<OneOf<Committed, Stale>> Published(
        IDocumentStore store,
        NpgsqlConnection connection,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint,
        ICountTable table,
        IColumnValues columnValues,
        IStagings staged
    )
    {
        // The transaction is opened here, so what Marten writes is stored only when it is committed here.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        // Reading a whole table locks all of it, and Postgres then refuses this commit if another one writes there.
        // Reading by key depends only on the rows that are read.
        session.QueueSqlCommand("set local enable_seqscan = off");
        // The stores of a seldom written entity raise its count in the same transaction.
        var outcome = await new StoreCommit(
            new ImprintedStores(
                blueprint,
                new PostgresStores(session, identities, changeStagingStores, columnValues),
                new PostgresCommitCounts(session, table)
            )
        ).Write(staged);
        // If the outcome is Stale, the transaction is not committed, and disposing it discards what the stores queued.
        return await outcome.Match(
            committed => Publish(session, connection, transaction, committed),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale)
        );
    }

    private static async Task Reset(NpgsqlConnection connection)
    {
        await using var reset = new NpgsqlCommand(SESSION_RESET, connection);
        await reset.ExecuteNonQueryAsync();
    }

    /// <summary>Creates the tables of the staged documents and of all documents the Marten store maps.</summary>
    private static async Task CreateTables(
        IDocumentStore store,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IStagings staged
    )
    {
        // Marten also asks for a table of StorageFeatures, for operations that have no document type.
        var documents = new HashSet<Type>(
            store.Options.AllKnownDocumentTypes()
                .Select(mapped => mapped.DocumentType)
        ) { typeof(StorageFeatures) };
        await using var session = store.LightweightSession();
        // Asking for the changes notes each kind of document. Writes throws for an entity without a readable id, before
        // Marten can throw a less clear exception.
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

    /// <summary>Committed, or Stale with the moved reads that made Postgres refuse.</summary>
    private static async Task<OneOf<Committed, Stale>> Publish(
        IDocumentSession session, NpgsqlConnection connection, NpgsqlTransaction transaction, Committed committed
    )
    {
        OneOf<Committed, Stale> outcome;
        // If Marten still has something to check after the batch, the commit is sent separately, which takes one more
        // round trip.
        var commitsInBatch = new IsDecidedByDatabase(session)
            .Holds();
        // After a deadlock, Marten sends the batch again in the same transaction. That one is aborted, so the second
        // failure would hide the deadlock.
        session.QueueOperation(commitsInBatch ? new BatchCommittingTransformOperation() : new DeadlockTransformOperation());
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
            // The batch of an added store may fail between two rows of one statement.
            if (!commitsInBatch)
                Forget(connection);
            throw;
        }
        await outcome.Match(
            _ => commitsInBatch ? Task.CompletedTask : transaction.CommitAsync(),
            _ => Task.CompletedTask
        );
        return outcome;
    }

    /// <summary>Makes the connection forget its prepared statements.</summary>
    private static void Forget(NpgsqlConnection connection)
    {
        // If a batch fails between two rows, Npgsql wrongly takes its later statements for prepared, and a pooled
        // connection keeps this error.
        if (connection.State == ConnectionState.Open && !Multiplexes(connection))
            connection.UnprepareAll();
    }

    /// <summary>Whether several users share one physical connection.</summary>
    private static bool Multiplexes(NpgsqlConnection connection) =>
        new NpgsqlConnectionStringBuilder(connection.ConnectionString).Multiplexing;

    /// <summary>Moved reads named by the exception and its inner ones.</summary>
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

    /// <summary>Change staging stores that note each kind of entity they have a store for.</summary>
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

    /// <summary>Change staging stores that note each kind of entity they have no store for.</summary>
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
