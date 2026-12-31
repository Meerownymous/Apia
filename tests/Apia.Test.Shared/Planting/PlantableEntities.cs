namespace Apia.Test.Shared.Planting;

/// <summary>Several entities of one kind to plant.</summary>
// They replace stored entities with the same ids.
public sealed class PlantableEntities<T>(params T[] entities)
    : PlantableEnvelope(async branch =>
    {
        foreach (var entity in entities)
            await branch.Save(entity);
    });
