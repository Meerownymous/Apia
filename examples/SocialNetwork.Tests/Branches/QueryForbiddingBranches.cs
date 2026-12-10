using System.Linq.Expressions;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace SocialNetwork.Tests.Branches;

/// <summary>The given branches, which read by id alone: every other read throws an UnauthorizedAccessException.</summary>
public sealed class QueryForbiddingBranches(IBranches inner) : BranchesEnvelope(() =>
    new QueryForbiddingBranch(
        inner.Branch()
    )
)
{
    private sealed class QueryForbiddingBranch(IBranch inner) : IBranch
    {
        public IRecall Recall() =>
            new QueryForbiddingRecall(
                inner.Recall()
            );

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }

    private sealed class QueryForbiddingRecall(IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => throw new UnauthorizedAccessException();

        public Task<T> Projection<T>(IProjectionQuery<T> query) => throw new UnauthorizedAccessException();

        public IEntities<T> Entities<T>() =>
            new QueryForbiddingEntities<T>(
                inner.Entities<T>()
            );
    }

    private sealed class QueryForbiddingEntities<T>(IEntities<T> inner) : IEntities<T>
    {
        public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

        public IAsyncEnumerable<T> All() => throw new UnauthorizedAccessException();

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            throw new UnauthorizedAccessException();
    }
}
