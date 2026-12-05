using System.Data;
using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// One attempt at a commit in a serializable transaction, throwing when the database refuses it; compose it
/// inside a <see cref="PatientCommitStep"/>.
/// </summary>
public sealed class PostgresCommitStep(IDocumentStore store) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var session = store.LightweightSession(IsolationLevel.Serializable);
        var outcome = await new StoreCommitStep(new PostgresStores(session)).Outcome(staged);
        // A stale outcome stages nothing, so this saves only a committed outcome's writes.
        await session.SaveChangesAsync();
        return outcome;
    }
}
