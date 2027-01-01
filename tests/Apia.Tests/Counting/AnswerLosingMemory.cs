using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Test.Shared;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>Memory whose commits write everything and then throw an IOException.</summary>
public sealed class AnswerLosingMemory(IMemory inner) : MemoryEnvelope(
    inner.Recall,
    () =>
        new AnswerLosingMemorizing(inner.Memorizing())
)
{
    private sealed class AnswerLosingMemorizing(IMemorizing inner) : MemorizingEnvelope(() =>
        new AnswerLosingBranch(inner.NewBranch())
    );

    private sealed class AnswerLosingBranch(IBranch inner)
        : BranchEnvelope(
            inner,
            inner.Recall,
            async () =>
            {
                await AssertBranch.Commits(() => inner.Commit());
                throw new IOException("The answer was lost.");
            }
        );
}
