using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>The given memory, whose commits go through and then throw an IOException.</summary>
public sealed class AnswerLosingMemory(IMemory inner) : MemoryEnvelope(
    inner.Recall,
    () =>
        new AnswerLosingBranches(
            inner.Branches()
        )
)
{
    private sealed class AnswerLosingBranches(IBranches inner) : BranchesEnvelope(() =>
        new AnswerLosingBranch(
            inner.Branch()
        )
    );

    private sealed class AnswerLosingBranch(IBranch inner) : IBranch
    {
        public IRecall Recall() => inner.Recall();

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public async Task<OneOf<Committed, Stale>> Commit()
        {
            await inner.Commit();
            throw new IOException("The answer was lost.");
        }
    }
}
