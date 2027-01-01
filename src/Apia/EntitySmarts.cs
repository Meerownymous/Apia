using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using OneOf;

namespace Apia;

/// <summary>Fluent access to entities: <c>branch.Entities&lt;Post&gt;()</c>.</summary>
public static class EntitySmarts
{
    /// <summary>Entities that this branch reads.</summary>
    public static IEntities<T> Entities<T>(this IBranch branch) => new EntitiesOfBranch<T>(branch);

    /// <summary>Entities that this memory reads.</summary>
    public static IEntities<T> Entities<T>(this IMemory memory) => new EntitiesOfMemory<T>(memory);

    /// <summary>Entity with this id, or a KeyNotFoundException if there is none.</summary>
    // It returns a Task, and none of our classes is a Task.
#pragma warning disable SNIP1025_InstantiatingSmart
    public static Task<T> EntityOrThrow<T>(this IEntities<T> entities, Guid id) =>
        entities.Entity(id)
            .Match(
                entity => entity,
                missing => throw new KeyNotFoundException($"There is no {typeof(T).Name} with the id {missing.Id}.")
            );

    /// <summary>Entity with this id, or the answer if there is none.</summary>
    public static Task<OneOf<T, TAnswer>> EntityOr<T, TAnswer>(this IEntities<T> entities, Guid id, TAnswer answer) =>
        entities.Entity(id)
            .Match(OneOf<T, TAnswer>.FromT0, _ => answer);
#pragma warning restore SNIP1025_InstantiatingSmart
}
