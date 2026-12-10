using System.Data;
using System.Diagnostics;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given commit, tried again where Postgres refuses it, until it goes through or a read has moved and the outcome
/// is Stale; refused for thirty seconds while every read stands, it throws TimeoutException.
/// </summary>
public sealed class RetryingCommit(IStores stores, ICommit inner)
    : CommitEnvelope(async staged =>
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
                var changed = await Overtaken(stores, staged);
                outcome = new Stale(changed);
                settled = changed.Count > 0;
                if (!settled && waited.Elapsed >= LONGEST_WAIT)
                    throw new TimeoutException(
                        $"Postgres refused this commit for longer than {LONGEST_WAIT}, and every time it did, "
                        + "asking the branch's reads again found all of them standing as they were read. "
                        + "The commit contradicts nothing and the database will not take it.",
                        refused
                    );
            }
        }
        return outcome;

    })
{
    private static readonly TimeSpan LONGEST_WAIT = TimeSpan.FromSeconds(30);

    /// <summary>The reads of the staged changes that the stores contradict.</summary>
    private static Task<IReadOnlyCollection<Changed>> Overtaken(IStores stores, IStagings staged) =>
        staged.Changes(stores)
            .StaleReads();

    private static bool Refusal(Exception thrown) =>
        Moved(thrown)
            || Reports(thrown, PostgresErrorCodes.SerializationFailure)
            || Reports(thrown, PostgresErrorCodes.DeadlockDetected)
            || Reports(thrown, PostgresErrorCodes.UniqueViolation);

    /// <summary>Whether a moved read refused the commit, as the exception or one it wraps reports.</summary>
    private static bool Moved(Exception thrown) =>
        thrown is DBConcurrencyException || (thrown.InnerException is { } wrapped && Moved(wrapped));

    private static bool Reports(Exception thrown, string state) =>
        thrown is PostgresException refused && refused.SqlState == state
            || (thrown.InnerException is { } wrapped && Reports(wrapped, state));
}
