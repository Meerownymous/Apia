using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;
using System.Linq.Expressions;

namespace SocialNetwork.Tests.Branches;

/// <summary>The given branches, which read by id alone: a question throws an UnauthorizedAccessException.</summary>
public sealed class QuestionForbiddingBranches(IBranches inner) : BranchesEnvelope(() =>
    new QuestionForbiddingBranch(
        inner.Branch()
    )
)
{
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

    private sealed class QuestionForbiddingRecall(IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => throw new UnauthorizedAccessException();

        public Task<T> Projection<T>(IProjectionQuery<T> query) => throw new UnauthorizedAccessException();

        public IEntities<T> Entities<T>() =>
            new QuestionForbiddingEntities<T>(
                inner.Entities<T>()
            );
    }

    private sealed class QuestionForbiddingEntities<T>(IEntities<T> inner) : IEntities<T>
    {
        public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

        public IAsyncEnumerable<T> All() => throw new UnauthorizedAccessException();

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            throw new UnauthorizedAccessException();
    }
}
