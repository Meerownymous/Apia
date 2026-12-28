using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>Commit that creates a missing table of commit counts.</summary>
public sealed class CountTableCreatingCommit(ICountTable table, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            outcome = await inner.Write(staged);
        }
        catch (Exception exception) when (MissesATable(exception))
        {
            await table.Create();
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
