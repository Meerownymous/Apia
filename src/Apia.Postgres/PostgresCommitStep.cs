using System.Data;
using System.Data.Common;
using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// One attempt at a commit in a serializable transaction, whose reads go out in the batch of its writes; it
/// throws when the database or a moved read refuses it, so compose it inside a <see cref="PatientCommitStep"/>.
/// </summary>
public sealed class PostgresCommitStep(
    IDocumentStore store, IIdentities identities, IStoresIn<IDocumentSession> stores)
    : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // The transaction belongs to this step, so whatever Marten writes lands only when this step commits it.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(SessionOptions.ForTransaction(transaction));
        var outcome = await new StoreCommitStep(new PostgresStores(session, identities, stores)).Outcome(staged);
        // A store that refused before the batch leaves a stale outcome, and disposing the transaction uncommitted
        // drops whatever the stores queued.
        await outcome.Match(_ => Commit(session, transaction), _ => Task.CompletedTask);
        return outcome;
    }

    /// <summary>
    /// Sends what the stores queued in the session as one batch and commits the transaction; a read that moved
    /// throws out of the batch, and the transaction rolls back.
    /// </summary>
    private static async Task Commit(IDocumentSession session, DbTransaction transaction)
    {
        await session.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
