using System.Linq.Expressions;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The entities that the given branch reads.</summary>
public sealed class BranchEntities<T>(IBranch branch) : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) =>
        branch.Recall()
            .Entities<T>()
            .Entity(id);

    public IAsyncEnumerable<T> All() =>
        branch.Recall()
            .Entities<T>()
            .All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        branch.Recall()
            .Entities<T>()
            .Matching(conditions);
}
