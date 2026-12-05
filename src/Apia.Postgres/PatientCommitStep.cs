using System.Diagnostics;
using Apia;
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
public sealed class PatientCommitStep(
    IDocumentStore store, IStoresIn<IDocumentSession> stores, ICommitStep inner) : ICommitStep
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        var waited = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return await inner.Outcome(staged);
            }
            catch (Exception refused) when (Refusal(refused))
            {
                var changed = await Overtaken(staged);
                if (changed.Count > 0)
                    return new Stale(changed);
                if (waited.Elapsed >= Patience)
                    throw new TimeoutException(
                        $"Postgres refused this commit for longer than {Patience}, and every time it did, "
                        + "asking the branch's reads again found all of them standing as they were read. "
                        + "The commit contradicts nothing and the database will not take it.",
                        refused);
            }
        }
    }

    /// <summary>The branch's reads another commit has written since, asked in a session of its own.</summary>
    private async Task<IReadOnlyCollection<Changed>> Overtaken(IStagings staged)
    {
        await using var naming = store.LightweightSession();
        return await new StagedBranchChanges(staged.Changes(new PostgresStores(naming, stores))).StaleReads();
    }

    private static bool Refusal(Exception thrown)
        => Reports(thrown, PostgresErrorCodes.SerializationFailure)
           || Reports(thrown, PostgresErrorCodes.DeadlockDetected)
           || Reports(thrown, PostgresErrorCodes.UniqueViolation)
           || Reports(thrown, PostgresErrorCodes.InFailedSqlTransaction)
           || Ended(thrown);

    private static bool Reports(Exception thrown, string state)
        => thrown is PostgresException refused && refused.SqlState == state
           || (thrown.InnerException is { } wrapped && Reports(wrapped, state));

    /// <summary>
    /// Whether Npgsql reports the transaction as already over, the shape a serialization failure takes
    /// once Marten's resilience pipeline has retried the batch and swallowed the 40001.
    /// </summary>
    private static bool Ended(Exception thrown)
        => thrown is InvalidOperationException && thrown.Source == typeof(NpgsqlTransaction).Assembly.GetName().Name
           || (thrown.InnerException is { } wrapped && Ended(wrapped));
}
