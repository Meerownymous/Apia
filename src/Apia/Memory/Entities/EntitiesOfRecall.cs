namespace Apia.Memory.Entities;

/// <summary>Entities of a recall.</summary>
public sealed class EntitiesOfRecall<T>(Func<IRecall> recall)
    : EntitiesEnvelope<T>(
        id =>
            recall()
                .Entities<T>()
                .Entity(id),
        () =>
            recall()
                .Entities<T>()
                .All(),
        conditions =>
            recall()
                .Entities<T>()
                .Matching(conditions)
    );
