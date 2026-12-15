using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>The given memorizing, whose branches read by id alone: a question throws UnauthorizedAccessException.</summary>
public sealed class QuestionForbiddingMemorizing(IMemorizing inner) : MemorizingEnvelope(() =>
    new QuestionForbiddingBranch(
        inner.NewBranch()
    )
)
{
    /// <summary>The given branch, whose recall reads by id alone.</summary>
    private sealed class QuestionForbiddingBranch(IBranch inner) : IBranch
    {
        public IRecall Recall() =>
            new QuestionForbiddingRecall(
                inner.Recall()
            );

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }

    /// <summary>
    /// The given recall, which reads by id alone: a query or a stream of entities throws UnauthorizedAccessException.
    /// </summary>
    private sealed class QuestionForbiddingRecall(IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => throw new UnauthorizedAccessException();

        public Task<T> Projection<T>(IProjectionQuery<T> query) => throw new UnauthorizedAccessException();

        public IEntities<T> Entities<T>() =>
            new QuestionForbiddingEntities<T>(
                inner.Entities<T>()
            );
    }

    /// <summary>The given entities, read by id alone: a stream of them throws an UnauthorizedAccessException.</summary>
    private sealed class QuestionForbiddingEntities<T>(IEntities<T> inner) : IEntities<T>
    {
        public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

        public IAsyncEnumerable<T> All() => throw new UnauthorizedAccessException();

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            throw new UnauthorizedAccessException();
    }
}
