using System.Data;
using Apia;
using Marten;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The one step of a commit on Postgres: a serializable transaction of its own, opened for the commit
/// and closed with it. The comparison of what the branch read and the write both happen inside it, so
/// the database refuses one of two commits whose reads and writes cannot be ordered — and refuses it
/// without any commit waiting on a lock it does not compete for.
/// <para>
/// The branch's own session stays outside this transaction, so reading through a branch holds nothing
/// open. A refusal names nothing itself, so the reads are asked once more in a transaction of their
/// own to find which of them the winning commit moved.
/// </para>
/// </summary>
public sealed class PostgresCommitStep(IDocumentStore store) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var session = store.LightweightSession(IsolationLevel.Serializable);
        try
        {
            var outcome = await new CommitStep(new PostgresStores(session)).Outcome(staged);
            // A stale outcome stages nothing, so saving here writes only what a committed one wrote.
            await session.SaveChangesAsync();
            return outcome;
        }
        catch (Exception refused) when (Lost(refused))
        {
            return new Stale(await Overtaken(staged, refused));
        }
    }

    private async Task<IReadOnlyCollection<Changed>> Overtaken(IStagings staged, Exception refused)
    {
        await using var naming = store.LightweightSession();
        return await new StagedBranchChanges(staged.Changes(new PostgresStores(naming))).StaleReads() is
            { Count: > 0 } changed
            ? changed
            : throw new InvalidOperationException(
                "The database refused this commit's transaction, but asking the branch's reads again "
                + "found every one of them standing as it was read. The refusal was therefore not a "
                + "commit that lost a race, and this commit is not stale.",
                refused);
    }

    private static bool Lost(Exception thrown)
        => Reports(thrown, PostgresErrorCodes.SerializationFailure)
           || Reports(thrown, PostgresErrorCodes.DeadlockDetected)
           || Reports(thrown, PostgresErrorCodes.UniqueViolation);

    private static bool Reports(Exception thrown, string state)
        => thrown is PostgresException refused && refused.SqlState == state
           || (thrown.InnerException is { } wrapped && Reports(wrapped, state));
}
