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
/// One attempt at a commit in a serializable transaction, whose reads go out in the batch of its writes and
/// answer Stale where one has moved; it throws when the database refuses it, so compose it inside a
/// <see cref="PatientCommitStep"/>.
/// </summary>
public sealed class PostgresCommitStep(
    IDocumentStore store, IIdentities identities, IStoresPerCommit<IDocumentSession> stores
)
    : CommitStepEnvelope(async staged =>
    {
        await Furnish(store, identities, stores, staged);
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // The transaction belongs to this step, so whatever Marten writes lands only when this step commits it.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        if (staged.Questions().Count > 0)
            await IndexOnly(connection, transaction);
        await using var session = store.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        var outcome = await Step(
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
    // Commits running at once rarely pick one record of a type among this many; measured in ADR-0038.
    private const int Spread = 64;

    /// <summary>The writing of a commit into these stores, once the questions it rests on are found standing.</summary>
    private static ICommitStep Step(IStores stores) =>
        new QuestionVerifyingCommitStep(
            stores,
            Spread,
            new TypeRecordingCommitStep(
                stores,
                Spread,
                new StoreCommitStep(stores)
            )
        );

    /// <summary>
    /// Has the transaction read through indexes, for a branch that asked questions: a sequential scan locks a whole
    /// table against serializable writers, and the type commits' table is small enough for Postgres to scan it
    /// whenever it may.
    /// </summary>
    private static async Task IndexOnly(DbConnection connection, DbTransaction transaction)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "set local enable_seqscan = off";
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Creates the document tables the commit touches before it takes its connection, the type commits among them:
    /// Marten creates a table on a connection of its own, and a pool as narrow as the turn has none left once every
    /// commit holds one.
    /// </summary>
    private static async Task Furnish(
        IDocumentStore store,
        IIdentities identities,
        IStoresPerCommit<IDocumentSession> stores,
        IStagings staged
    )
    {
        var documents = new HashSet<Type> { typeof(TypeCommit) };
        await using var session = store.LightweightSession();
        // Asking for the changes notes each document type. Resolving them throws for an entity no id can be read
        // from, ahead of anything Marten would say about its type.
        new StagedBranchChanges(
            staged.Changes(
                new PostgresStores(
                    session,
                    identities,
                    new StoresNotingDocumentTypes(stores, documents)
                )
            )
        )
            .Resolution();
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

    /// <summary>The given specialised stores, noting every type they leave to a Marten document table.</summary>
    private sealed class StoresNotingDocumentTypes(IStoresPerCommit<IDocumentSession> inner, ICollection<Type> documents)
        : IStoresPerCommit<IDocumentSession>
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
