using System.Collections.Concurrent;
using Apia.Memory.Vault;
using Apia.Query;
using OneOf;

namespace Apia.Memory;

/// <summary>A recall that records every entity type opened through it into the given collection; a query asked within answers through the given warps or through this recall, so its types are recorded too.</summary>
public sealed class TypeObservingRecall(IRecall inner, IWarps warps, IProducerConsumerCollection<Type> opened) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
        => warps.Results(query, this, new UnscopedConditions()).Match(
            results => Recorded(results, Named(warps.ReadTypes(query)), opened),
            _ => query.Results(this));

    public Task<T> Projection<T>(IProjectionQuery<T> query)
        => warps.Result(query, this, new UnscopedConditions()).Match(
            result => Recorded(result, Named(warps.ReadTypes(query)), opened),
            _ => query.Result(this));

    public IVault<T> Vault<T>()
        => Recorded(inner.Vault<T>(), [typeof(T)], opened);

    /// <summary>The given answer, once the named types are recorded as opened.</summary>
    private static TAnswer Recorded<TAnswer>(
        TAnswer answer,
        IEnumerable<Type> named,
        IProducerConsumerCollection<Type> opened)
    {
        foreach (var type in named)
            opened.TryAdd(type);
        return answer;
    }

    /// <summary>The types a warp names, none where no warp was given.</summary>
    private static IEnumerable<Type> Named(OneOf<IEnumerable<Type>, None> readTypes)
        => readTypes.Match(named => named, _ => Type.EmptyTypes);
}
