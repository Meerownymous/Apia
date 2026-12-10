using System.Collections.Concurrent;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory;

/// <summary>
/// The given recall, recording every entity type a query opens while it answers; a query asked within counts for the
/// outer one, and a warp's types are the ones it names.
/// </summary>
public sealed class TypeObservingRecall(IRecall inner, IWarps warps, IProducerConsumerCollection<Type> opened) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        warps.Results(query, this, new AlwaysTrue<T>())
            .Match(
                results =>
                    Recorded(
                        results,
                        Named(
                            warps.ReadTypes(query)
                        ),
                        opened
                    ),
                _ => query.Results(this)
            );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        warps.Result(query, this)
            .Match(
                result =>
                    Recorded(
                        result,
                        Named(
                            warps.ReadTypes(query)
                        ),
                        opened
                    ),
                _ => query.Result(this)
            );

    public IEntities<T> Entities<T>() =>
        Recorded(inner.Entities<T>(), [typeof(T)], opened);

    /// <summary>The given answer, once the named types are recorded as opened.</summary>
    private static TAnswer Recorded<TAnswer>(
        TAnswer answer,
        IEnumerable<Type> named,
        IProducerConsumerCollection<Type> opened
    )
    {
        foreach (var type in named)
            opened.TryAdd(type);
        return answer;
    }

    /// <summary>The types a warp names, none where there is no warp.</summary>
    private static IEnumerable<Type> Named(OneOf<IEnumerable<Type>, None> readTypes) =>
        readTypes.Match(named => named, _ => Type.EmptyTypes);
}
