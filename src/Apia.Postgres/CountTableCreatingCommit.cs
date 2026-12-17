using Apia.Memory.Branch.Commit;

namespace Apia.Postgres;

/// <summary>The given commit, which creates the table of commit counts ahead of every write, where it is missing.</summary>
public sealed class CountTableCreatingCommit(ICountTable table, ICommit inner)
    : CommitEnvelope(async staged =>
    {
        await table.Create();
        return await inner.Write(staged);
    });
