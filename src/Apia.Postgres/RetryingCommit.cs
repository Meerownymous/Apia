using System.Data;
using System.Diagnostics;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given commit, tried again where Postgres refuses it; a moved read makes it Stale, and thirty seconds of
/// refusals throw TimeoutException.
/// </summary>
public sealed class RetryingCommit(IStores stores, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        var waitedTime = Stopwatch.StartNew();
        OneOf<Committed, Stale> outcome = new Stale([]);
        var settled = false;
        while (!settled)
        {
            try
            {
                outcome = await inner.Write(staged);
                settled = true;
            }
            catch (Exception exception) when (Refuses(exception))
            {
                var changes = await OvertakenReads(stores, staged);
                outcome = new Stale(changes);
                settled = changes.Count > 0;
                if (!settled && waitedTime.Elapsed.TotalSeconds >= LONGEST_WAIT_SECONDS)
                    throw new TimeoutException(
                        $"Postgres refused this commit for longer than {LONGEST_WAIT_SECONDS} seconds, and every time it did, "
                        + "asking the branch's reads again found all of them standing as they were read. "
                        + "The commit contradicts nothing and the database will not take it.",
                        exception
                    );
            }
        }
        return outcome;

    })
{
    private const int LONGEST_WAIT_SECONDS = 30;

    /// <summary>The reads of the staged changes that the stores contradict.</summary>
    private static Task<IReadOnlyCollection<Changed>> OvertakenReads(IStores stores, IStagings staged) =>
        staged.Changes(stores)
            .StaleReads();

    private static bool Refuses(Exception exception) =>
        ReportsAMovedRead(exception)
            || Reports(exception, PostgresErrorCodes.SerializationFailure)
            || Reports(exception, PostgresErrorCodes.DeadlockDetected)
            || Reports(exception, PostgresErrorCodes.UniqueViolation);

    /// <summary>Whether a moved read refused the commit, as the exception or one it wraps reports.</summary>
    private static bool ReportsAMovedRead(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is DBConcurrencyException || (exception.InnerException is { } innerException && ReportsAMovedRead(innerException));
#pragma warning restore STRICT1022

    private static bool Reports(Exception exception, string state) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is PostgresException reported && reported.SqlState == state
            || (exception.InnerException is { } innerException && Reports(innerException, state));
#pragma warning restore STRICT1022
}
