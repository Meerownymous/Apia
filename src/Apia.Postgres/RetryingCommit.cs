using System.Data;
using System.Diagnostics;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>Commit, tried again while Postgres refuses it.</summary>
// Stale if a read has moved. Throws TimeoutException after thirty seconds of refusals.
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

    /// <summary>Reads of the staged changes that have moved.</summary>
    private static Task<IReadOnlyCollection<Changed>> OvertakenReads(IStores stores, IStagings staged) =>
        staged.Changes(stores)
            .StaleReads();

    private static bool Refuses(Exception exception) =>
        ReportsAMovedRead(exception)
            || Reports(exception, PostgresErrorCodes.SerializationFailure)
            || Reports(exception, PostgresErrorCodes.DeadlockDetected)
            || Reports(exception, PostgresErrorCodes.UniqueViolation);

    /// <summary>Whether the exception, or an inner one, reports a moved read.</summary>
    private static bool ReportsAMovedRead(Exception exception) =>
        new ExceptionChain(exception)
            .OfType<DBConcurrencyException>()
            .Any();

    private static bool Reports(Exception exception, string state) =>
        new ExceptionChain(exception)
            .OfType<PostgresException>()
            .Any(failure => failure.SqlState == state);
}
