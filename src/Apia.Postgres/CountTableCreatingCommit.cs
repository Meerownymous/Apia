using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>Commit that creates the table of commit counts if it is missing.</summary>
public sealed class CountTableCreatingCommit(ISessionCounts counts, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            outcome = await inner.Write(staged);
        }
        catch (Exception exception) when (MissesATable(exception))
        {
            await counts.Create();
            outcome = await inner.Write(staged);
        }
        return outcome;
    })
{
    private static bool MissesATable(Exception exception) =>
        new ExceptionChain(exception)
            .OfType<PostgresException>()
            .Any(failure => failure.SqlState == PostgresErrorCodes.UndefinedTable);
}
