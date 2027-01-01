using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Tests.Counting;

/// <summary>Memory whose first commits return only once all of them are done.</summary>
public sealed class CommitGatedMemory : MemoryEnvelope
{
    /// <summary>Memory that holds this many commits back.</summary>
    public CommitGatedMemory(IMemory inner, int commits) : this(inner, new CountdownEvent(commits)) { }

    private CommitGatedMemory(IMemory inner, CountdownEvent openCommits)
        : base(
            inner.Recall,
            () => new GatedMemorizing(inner.Memorizing(), openCommits)
        )
    {
    }

    private sealed class GatedMemorizing(IMemorizing inner, CountdownEvent openCommits)
        : MemorizingEnvelope(() => new GatedBranch(inner.NewBranch(), openCommits));

    private sealed class GatedBranch(IBranch inner, CountdownEvent openCommits)
        : BranchEnvelope(
            inner,
            inner.Recall,
            async () =>
            {
                var outcome = await inner.Commit();
                if (!openCommits.IsSet)
                {
                    openCommits.Signal();
                    await Task.Run(openCommits.Wait);
                }
                return outcome;
            }
        );
}
