using System.Collections.Concurrent;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>The recall of the given entities, which evaluates the values of every condition before it reads.</summary>
public sealed class AsRecall(IAllEntities all) : IRecall
{
    // Every read passes here, so what stands around the entities is made once. Most recalls meet few entities.
    private readonly ConcurrentDictionary<Type, object> resolvingEntities = new(1, 1);

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => query.Results(this);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => query.Result(this);

    public IEntities<T> Entities<T>() =>
        // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
        (IEntities<T>)resolvingEntities.GetOrAdd(
            typeof(T),
            static (_, entities) => new ConditionResolvingEntities<T>(entities.Entities<T>()),
            all
        );
#pragma warning restore STRICT1021
}
