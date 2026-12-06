using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// Read access to the entities of type T through a branch, which remembers each stream as a question asked of the
/// given recall, its conditions held at the values they had when asked; a read by id goes to the given vault.
/// </summary>
public sealed class RememberingVault<T>(IRecall remembering, IVault<T> inner) : IVault<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => remembering.Aggregate(new AllEntities<T>());

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => remembering.Aggregate(
            new MatchingEntities<T>(
                conditions
                    .Select(condition =>
                        new TranslatableCondition<T>(new ValuedCondition<T>(condition).Statement()).Statement())
                    .ToList()));
}
