using Apia.Memory.Branch.Commit;
using Apia.Tests.Storing;

namespace Apia.Tests.Postgres;

/// <summary>The given commit, which notes how many entities each write saves or removes.</summary>
public sealed class WriteNotingCommit(ICommit inner, List<int> writes)
    : CommitEnvelope(staged =>
    {
        lock (writes)
            writes.Add(
                staged.Changes(new ReadOnlyStores())
                    .Writes()
                    .Count
            );
        return inner.Write(staged);
    });
