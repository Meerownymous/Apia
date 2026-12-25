using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia;

/// <summary>Fluent access to the entities of a branch or a memory: <c>branch.Entities&lt;Post&gt;()</c>.</summary>
public static class EntitySmarts
{
    /// <summary>The entities that this branch reads.</summary>
    public static IEntities<T> Entities<T>(this IBranch branch) => new BranchEntities<T>(branch);

    /// <summary>The entities that this memory reads.</summary>
    public static IEntities<T> Entities<T>(this IMemory memory) => new MemoryEntities<T>(memory);

    /// <summary>The entity with the given id; an id that holds nothing throws <see cref="KeyNotFoundException"/>.</summary>
    public static Task<T> EntityOrThrow<T>(this IEntities<T> entities, Guid id) =>
        entities.Entity(id)
            .Match(
                entity => entity,
                missing => throw new KeyNotFoundException($"There is no {typeof(T).Name} with the id {missing.Id}.")
            );
}
