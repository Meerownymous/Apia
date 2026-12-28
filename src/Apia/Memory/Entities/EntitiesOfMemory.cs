namespace Apia.Memory.Entities;

/// <summary>Entities that a memory reads.</summary>
public sealed class EntitiesOfMemory<T>(IMemory memory)
    : EntitiesEnvelope<T>(
        id =>
            memory.Recall()
                .Entities<T>()
                .Entity(id),
        () =>
            memory.Recall()
                .Entities<T>()
                .All(),
        conditions =>
            memory.Recall()
                .Entities<T>()
                .Matching(conditions)
    );
