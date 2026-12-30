using System.Data;
using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Marten;
using Marten.Internal.Operations;
using Marten.Services;
using Marten.Storage;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>Commit that runs in one serializable Postgres transaction.</summary>
// If Postgres refuses it and the moved reads are known, it is Stale. Otherwise it throws. Commits to other rows don't
// affect it.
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
        await CreateTablesBeforeTransaction(store, identities, changeStagingStores, staged);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        var addedStores = new List<Type>();
        OneOf<Committed, Stale> published;
        try
        {
            published = await CommitTransaction(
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
            if (addedStores.Count > 0 && connection.State == ConnectionState.Open)
                await Reset(connection);
        }
        return published;
    })
{
    /// <summary>Commit with its own column values.</summary>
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

    private const string SESSION_RESET =
        "set session authorization default; reset all; close all; unlisten *; select pg_advisory_unlock_all(); "
        + "discard sequences; discard temp";

    private static async Task<OneOf<Committed, Stale>> CommitTransaction(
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
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        AvoidLockingWholeTables(session);
        var outcome = await new StoreCommit(
            new ImprintedStores(
                blueprint,
                new PostgresStores(session, identities, changeStagingStores, columnValues),
                new PostgresCommitCounts(session, table)
            )
        ).Write(staged);
        return await outcome.Match(
            committed => PublishUnlessStale(session, connection, transaction, committed),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale)
        );
    }

    private static void AvoidLockingWholeTables(IDocumentSession session) =>
        session.QueueSqlCommand("set local enable_seqscan = off");

    private static IStorageOperation OperationKeepingDeadlockVisible(bool commitsInBatch) =>
        commitsInBatch ? new BatchCommittingTransformOperation() : new DeadlockTransformOperation();

    private static async Task Reset(NpgsqlConnection connection)
    {
        await using var reset = new NpgsqlCommand(SESSION_RESET, connection);
        await reset.ExecuteNonQueryAsync();
    }

    private static async Task CreateTablesBeforeTransaction(
        IDocumentStore store,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IStagings staged
    )
    {
        var documents = new HashSet<Type>(
            store.Options.AllKnownDocumentTypes()
                .Select(mapped => mapped.DocumentType)
        ) { typeof(StorageFeatures) };
        await using var session = store.LightweightSession();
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

    private static async Task<OneOf<Committed, Stale>> PublishUnlessStale(
        IDocumentSession session, NpgsqlConnection connection, NpgsqlTransaction transaction, Committed committed
    )
    {
        OneOf<Committed, Stale> outcome;
        var commitsInBatch = new IsDecidedByDatabase(session)
            .Holds();
        session.QueueOperation(
            OperationKeepingDeadlockVisible(commitsInBatch)
        );
        try
        {
            await session.SaveChangesAsync();
            outcome = committed;
        }
        catch (Exception exception) when (StaleReads(exception)
            .Any()
        )
        {
            outcome = new Stale(
                StaleReads(exception)
                    .ToList()
            );
        }
        catch
        {
            await transaction.DisposeAsync();
            if (!commitsInBatch)
                ForgetWronglyPreparedStatements(connection);
            throw;
        }
        await outcome.Match(
            _ => commitsInBatch ? Task.CompletedTask : transaction.CommitAsync(),
            _ => Task.CompletedTask
        );
        return outcome;
    }

    private static void ForgetWronglyPreparedStatements(NpgsqlConnection connection)
    {
        if (connection.State == ConnectionState.Open && !SharesPhysicalConnection(connection))
            connection.UnprepareAll();
    }

    private static bool SharesPhysicalConnection(NpgsqlConnection connection) =>
        new NpgsqlConnectionStringBuilder(connection.ConnectionString).Multiplexing;

    private static IEnumerable<Changed> StaleReads(Exception exception) =>
#pragma warning disable SNIP1022_ClassQuestion
        (exception.Data[typeof(Changed)] is IReadOnlyCollection<Changed> movedReads ? movedReads : Array.Empty<Changed>())
#pragma warning restore SNIP1022_ClassQuestion
            .Concat(
                WrappedExceptions(exception)
                    .SelectMany(StaleReads)
            );

    private static IEnumerable<Exception> WrappedExceptions(Exception exception) =>
#pragma warning disable SNIP1022_ClassQuestion
        exception switch
        {
            AggregateException many => many.InnerExceptions,
            { InnerException: { } one } => new[] { one },
            _ => Array.Empty<Exception>()
        };
#pragma warning restore SNIP1022_ClassQuestion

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

    /// <summary>Change staging stores that note each kind of entity they don't have a store for.</summary>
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
