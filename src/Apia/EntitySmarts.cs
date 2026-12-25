using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Entities;

namespace Apia;

/// <summary>Fluent access to entities: <c>branch.Entities&lt;Post&gt;()</c>.</summary>
public static class EntitySmarts
{
    /// <summary>Entities this branch reads.</summary>
    public static IEntities<T> Entities<T>(this IBranch branch) => new BranchEntities<T>(branch);

    /// <summary>Entities this memory reads.</summary>
    public static IEntities<T> Entities<T>(this IMemory memory) => new MemoryEntities<T>(memory);

    /// <summary>Entity with this id, or KeyNotFoundException.</summary>
    public static Task<T> EntityOrThrow<T>(this IEntities<T> entities, Guid id) =>
        entities.Entity(id)
            .Match(
                entity => entity,
                missing => throw new KeyNotFoundException($"There is no {typeof(T).Name} with the id {missing.Id}.")
            );
}
