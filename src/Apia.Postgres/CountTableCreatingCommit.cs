using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>The given commit, which creates the table of commit counts where a raise finds it missing, and writes again.</summary>
public sealed class CountTableCreatingCommit(ICountTable table, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        OneOf<Committed, Stale> outcome;
        try
        {
            outcome = await inner.Write(staged);
        }
        // A memory without a seldom written entity never raises, and so never creates the table. A commit may hold the
        // last connection of a narrow pool, so the table is created after it, on a connection of its own.
        catch (Exception exception) when (MissesATable(exception))
        {
            await table.Create();
            outcome = await inner.Write(staged);
        }
        return outcome;
    })
{
    /// <summary>Whether Postgres found a table missing, as the exception or one it wraps reports.</summary>
    private static bool MissesATable(Exception exception) =>
        // .NET tells failures apart by their class alone, and no catch clause sees the ones they wrap.
#pragma warning disable STRICT1022
        exception is PostgresException { SqlState: PostgresErrorCodes.UndefinedTable }
            || (exception.InnerException is { } innerException && MissesATable(innerException));
#pragma warning restore STRICT1022
}
