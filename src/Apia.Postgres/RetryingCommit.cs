using System.Data;
using System.Diagnostics;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>Commit that is tried again while Postgres refuses it.</summary>
// If a read has moved, it is Stale. If Postgres still refuses after thirty seconds, it throws TimeoutException.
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
                var changes = await StaleReads(stores, staged);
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

    private static Task<IReadOnlyCollection<Changed>> StaleReads(IStores stores, IStagings staged) =>
        staged.Changes(stores)
            .StaleReads();

    private static bool Refuses(Exception exception) =>
        ReportsStaleRead(exception)
            || Reports(exception, PostgresErrorCodes.SerializationFailure)
            || Reports(exception, PostgresErrorCodes.DeadlockDetected)
            || Reports(exception, PostgresErrorCodes.UniqueViolation);

    private static bool ReportsStaleRead(Exception exception) =>
        new ExceptionChain(exception)
            .OfType<DBConcurrencyException>()
            .Any();

    private static bool Reports(Exception exception, string state) =>
        new ExceptionChain(exception)
            .OfType<PostgresException>()
            .Any(failure => failure.SqlState == state);
}
