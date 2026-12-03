using System.Diagnostics;
using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Marten;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit on Postgres as serializable isolation makes it: one that outlasts the database's own
/// refusals. Postgres refuses a transaction whose reads and writes it could not order, and it refuses
/// transactions that contradict nothing — two commits inserting different entities of one type take
/// the same predicate lock, and one of them loses it. A refused commit is therefore asked about: a
/// read of the branch that has moved makes it stale, and a refusal that contradicts none of its reads
/// leaves a commit that still stands, which is tried again.
/// <para>
/// Trying again is what keeps a use case from telling the backends apart. Ram and File order their
/// commits through a turn, so a commit there waits and then happens; on Postgres nobody waits, and the
/// waiting arrives as a refusal. Both end the same way, and both give up after the same patience.
/// </para>
/// </summary>
public sealed class PatientCommitStep(IDocumentStore store, ICommitStep inner) : ICommitStep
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

    /// <summary>Which of the branch's reads another commit has written since, asked outside any
    /// transaction of this commit's own so that a refused one cannot answer for itself.</summary>
    private async Task<IReadOnlyCollection<Changed>> Overtaken(IStagings staged)
    {
        await using var naming = store.LightweightSession();
        return await new StagedBranchChanges(staged.Changes(new PostgresStores(naming))).StaleReads();
    }

    private static bool Refusal(Exception thrown)
        => Reports(thrown, PostgresErrorCodes.SerializationFailure)
           || Reports(thrown, PostgresErrorCodes.DeadlockDetected)
           || Reports(thrown, PostgresErrorCodes.UniqueViolation)
           || Ended(thrown);

    private static bool Reports(Exception thrown, string state)
        => thrown is PostgresException refused && refused.SqlState == state
           || (thrown.InnerException is { } wrapped && Reports(wrapped, state));

    /// <summary>
    /// Whether Npgsql reports the transaction as already over. Npgsql counts a serialization failure
    /// among the transient errors, so Marten's own resilience pipeline runs the batch again on the
    /// transaction the database has just ended, and the refusal that caused it is swallowed on the
    /// way. What arrives is Npgsql objecting to a transaction that has completed, with the 40001
    /// nowhere in the chain. A transaction the database ended is a refusal however it is reported.
    /// </summary>
    private static bool Ended(Exception thrown)
        => thrown is InvalidOperationException && thrown.Source == typeof(NpgsqlTransaction).Assembly.GetName().Name
           || (thrown.InnerException is { } wrapped && Ended(wrapped));
}
