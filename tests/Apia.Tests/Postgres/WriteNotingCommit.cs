using Apia.Memory.Branch.Commit;
using Apia.Tests.Storing;

namespace Apia.Tests.Postgres;

/// <summary>The given commit, noting how many entities each write saves or removes.</summary>
public sealed class WriteNotingCommit(ICommit inner, List<int> writes)
    : CommitEnvelope(staged =>
    {
        lock (writes)
            writes.Add(
                staged.Changes(new WriteRefusingStores())
                    .Writes()
                    .Count
            );
        return inner.Write(staged);
    });
