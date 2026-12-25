using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>The given memorizing, whose branches read by id only.</summary>
// A query or a stream of entities throws UnauthorizedAccessException.
public sealed class QuestionForbiddingMemorizing(IMemorizing inner) : MemorizingEnvelope(() =>
    new QuestionForbiddingBranch(
        inner.NewBranch()
    )
)
{
    /// <summary>The given branch, whose recall reads by id only.</summary>
    private sealed class QuestionForbiddingBranch(IBranch inner)
        : BranchEnvelope(
            inner,
            () =>
                new QuestionForbiddingRecall(
                    inner.Recall()
                ),
            inner.Commit
        );

    /// <summary>The given recall, which reads by id only.</summary>
    private sealed class QuestionForbiddingRecall(IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => throw new UnauthorizedAccessException();

        public Task<T> Projection<T>(IProjectionQuery<T> query) => throw new UnauthorizedAccessException();

        public IEntities<T> Entities<T>() =>
            new QuestionForbiddingEntities<T>(
                inner.Entities<T>()
            );
    }

    /// <summary>The given entities, which are read by id only.</summary>
    private sealed class QuestionForbiddingEntities<T>(IEntities<T> inner)
        : EntitiesEnvelope<T>(
            inner.Entity,
            () => throw new UnauthorizedAccessException(),
            _ => throw new UnauthorizedAccessException()
        );
}
