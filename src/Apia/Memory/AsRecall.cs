using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>The recall of the given entities, which holds every condition to Apia's condition language.</summary>
public sealed class AsRecall(IAllEntities all) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

    public IEntities<T> Entities<T>() =>
        new ConditionResolvingEntities<T>(
            new ConditionVerifyingEntities<T>(all.Entities<T>())
        );
}
