using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Tests.Storing;

/// <summary>Recall that gives entities of one kind by id only once the gate opens.</summary>
public sealed class GatedRecall<TGated>(Task gate, IRecall inner) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) => inner.Aggregate(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) => inner.Projection(query);

    public IEntities<T> Entities<T>() =>
        new GatedEntities<T>(
            typeof(T) == typeof(TGated) ? gate : Task.CompletedTask,
            inner.Entities<T>()
        );

    /// <summary>Entities that are given by id only once the gate opens.</summary>
    private sealed class GatedEntities<T>(Task gate, IEntities<T> inner)
        : EntitiesEnvelope<T>(
            async id =>
            {
                await gate;
                return await inner.Entity(id);
            },
            inner.All,
            inner.Matching
        );
}
