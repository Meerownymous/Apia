using System.Data;
using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The one step of a commit on Postgres: a serializable transaction of its own, opened for the commit
/// and closed with it. The comparison of what the branch read and the write both happen inside it, so
/// the database refuses one of two commits whose reads and writes cannot be ordered — and refuses it
/// without any commit waiting on a lock it does not compete for.
/// <para>
/// The branch's own session stays outside this transaction, so reading through a branch holds nothing
/// open. A refusal leaves this step as an exception, because a refusal says nothing about why: what it
/// means for the commit is <see cref="PatientCommitStep"/>'s to answer.
/// </para>
/// </summary>
public sealed class PostgresCommitStep(IDocumentStore store) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var session = store.LightweightSession(IsolationLevel.Serializable);
        var outcome = await new StoreCommitStep(new PostgresStores(session)).Outcome(staged);
        // A stale outcome stages nothing, so saving here writes only what a committed one wrote.
        await session.SaveChangesAsync();
        return outcome;
    }
}
