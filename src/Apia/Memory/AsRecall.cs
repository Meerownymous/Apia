using Apia.Kinds;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>The recall that reads from the given entities.</summary>
// It computes the values in a condition before it reads, such as a variable that the condition uses.
public sealed class AsRecall(IAllEntities all) : IRecall
{
    // Every read passes here, so the wrapper around the entities is made once. Most recalls read few kinds of entities.
    private readonly KeptKindValues resolvingEntities = new();

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

    public IEntities<T> Entities<T>() =>
        resolvingEntities.Value<IEntities<T>, IAllEntities>(
            all,
            static entities => new ConditionResolvingEntities<T>(entities.Entities<T>())
        );
}
