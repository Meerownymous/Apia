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
/// One attempt at a commit in a serializable transaction, throwing when the database refuses it; compose it
/// inside a <see cref="PatientCommitStep"/>.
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
        // A stale outcome's writes ran in the transaction too, and disposing it uncommitted rolls them back.
        await outcome.Match(_ => Committed(session, transaction), _ => Task.CompletedTask);
        return outcome;
    }

    /// <summary>The transaction committed, with whatever a specialised store left queued in the session.</summary>
    private static async Task Committed(IDocumentSession session, DbTransaction transaction)
    {
        await session.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
