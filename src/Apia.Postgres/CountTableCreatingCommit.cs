using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// The given commit, which creates the table of commit counts if it is missing, and then writes again.
/// </summary>
public sealed class CountTableCreatingCommit(ICountTable table, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            outcome = await inner.Write(staged);
        }
        // Only a memory with a seldom written entity needs the table. It is created after the failed commit, for that
        // commit may have the last connection of a small pool.
        catch (Exception exception) when (MissesATable(exception))
        {
            await table.Create();
            outcome = await inner.Write(staged);
        }
        return outcome;
    })
{
    /// <summary>Whether the exception, or one inside it, says that Postgres did not find a table.</summary>
    private static bool MissesATable(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is PostgresException { SqlState: PostgresErrorCodes.UndefinedTable }
            || (exception.InnerException is { } innerException && MissesATable(innerException));
#pragma warning restore STRICT1022
}
