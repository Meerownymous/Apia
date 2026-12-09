using System.Data;
using System.Diagnostics;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit that outlasts Postgres's refusals: it tries again while every read of the branch stands and answers
/// Stale once one has moved.
/// </summary>
/// <remarks>
/// A commit the database keeps refusing while every read stands ends in TimeoutException after thirty seconds.
/// </remarks>
public sealed class RetryingCommitStep(
    IDocumentStore store, IIdentities identities, IStoresPerCommit<IDocumentSession> stores, ICommitStep inner
)
    : CommitStepEnvelope(async staged =>
    {
        var waited = Stopwatch.StartNew();
        OneOf<Committed, Stale> outcome = new Stale([]);
        var settled = false;
        while (!settled)
        {
            try
            {
                outcome = await inner.Outcome(staged);
                settled = true;
            }
            catch (Exception refused) when (Refusal(refused))
            {
                var changed = await Overtaken(store, identities, stores, staged);
                outcome = new Stale(changed);
                settled = changed.Count > 0;
                if (!settled && waited.Elapsed >= Patience)
                    throw new TimeoutException(
                        $"Postgres refused this commit for longer than {Patience}, and every time it did, "
                        + "asking the branch's reads again found all of them standing as they were read. "
                        + "The commit contradicts nothing and the database will not take it.",
                        refused
                    );
            }
        }
        return outcome;

    })
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);



    /// <summary>The branch's reads another commit has written since, asked in a session of its own.</summary>
    private static async Task<IReadOnlyCollection<Changed>> Overtaken(
        IDocumentStore store,
        IIdentities identities,
        IStoresPerCommit<IDocumentSession> stores,
        IStagings staged
    )
    {
        await using var naming = store.LightweightSession();
        return await new StagedBranchChanges(
            staged.Changes(
                new PostgresStores(naming, identities, stores)
            )
        )
            .StaleReads();
    }

    private static bool Refusal(Exception thrown) =>
        Moved(thrown)
            || Reports(thrown, PostgresErrorCodes.SerializationFailure)
            || Reports(thrown, PostgresErrorCodes.DeadlockDetected)
            || Reports(thrown, PostgresErrorCodes.UniqueViolation);

    /// <summary>Whether a read the commit stands on refused it, as the exception or one it wraps reports.</summary>
    private static bool Moved(Exception thrown) =>
        thrown is DBConcurrencyException || (thrown.InnerException is { } wrapped && Moved(wrapped));

    private static bool Reports(Exception thrown, string state) =>
        thrown is PostgresException refused && refused.SqlState == state
            || (thrown.InnerException is { } wrapped && Reports(wrapped, state));
}
