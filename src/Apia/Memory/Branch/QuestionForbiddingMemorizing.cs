using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>Memorizing whose branches can only read by id.</summary>
// A query or a stream of entities throws UnauthorizedAccessException.
public sealed class QuestionForbiddingMemorizing(IMemorizing inner) : MemorizingEnvelope(() =>
    new QuestionForbiddingBranch(inner.NewBranch())
)
{
    /// <summary>Branch whose recall can only read by id.</summary>
    private sealed class QuestionForbiddingBranch(IBranch inner)
        : BranchEnvelope(
            inner,
            () =>
                new QuestionForbiddingRecall(inner.Recall()),
            inner.Commit
        );

    /// <summary>Recall that can only read by id.</summary>
    private sealed class QuestionForbiddingRecall(IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => throw new UnauthorizedAccessException();

        public Task<T> Projection<T>(IProjectionQuery<T> query) => throw new UnauthorizedAccessException();

        public IEntities<T> Entities<T>() =>
            new QuestionForbiddingEntities<T>(inner.Entities<T>());
    }

    /// <summary>Entities that can only be read by id.</summary>
    private sealed class QuestionForbiddingEntities<T>(IEntities<T> inner)
        : EntitiesEnvelope<T>(
            inner.Entity,
            () => throw new UnauthorizedAccessException(),
            _ => throw new UnauthorizedAccessException()
        );
}
