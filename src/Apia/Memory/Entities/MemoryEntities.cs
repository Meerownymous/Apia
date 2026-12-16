namespace Apia.Memory.Entities;

/// <summary>The entities that the given memory reads.</summary>
public sealed class MemoryEntities<T>(IMemory memory)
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
