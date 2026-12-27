using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia;

/// <summary>Fluent access to entities: <c>branch.Entities&lt;Post&gt;()</c>.</summary>
public static class EntitySmarts
{
    /// <summary>Entities this branch reads.</summary>
    public static IEntities<T> Entities<T>(this IBranch branch) => new EntitiesOfRecall<T>(branch.Recall);

    /// <summary>Entities this memory reads.</summary>
    public static IEntities<T> Entities<T>(this IMemory memory) => new EntitiesOfRecall<T>(memory.Recall);

    /// <summary>Entity with this id, or KeyNotFoundException.</summary>
    // It answers a Task, which no class of ours is.
#pragma warning disable STRICT1025
    public static Task<T> EntityOrThrow<T>(this IEntities<T> entities, Guid id) =>
        entities.Entity(id)
            .Match(
                entity => entity,
                missing => throw new KeyNotFoundException($"There is no {typeof(T).Name} with the id {missing.Id}.")
            );
#pragma warning restore STRICT1025
}
