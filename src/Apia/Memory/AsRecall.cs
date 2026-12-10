using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// What a memory gives back over the given entities: a query answers by itself, and every condition is held to Apia's
/// condition language.
/// </summary>
public sealed class AsRecall(IAllEntities all) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

    public IEntities<T> Entities<T>() =>
        new ConditionResolvingEntities<T>(
            new ConditionVerifyingEntities<T>(all.Entities<T>())
        );
}
