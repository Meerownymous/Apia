namespace Apia.Test.Shared.Planting;

/// <summary>One entity to plant, together with its belongings.</summary>
// It replaces a stored entity with the same id.
public sealed class PlantableEntity<T>(T entity, params IBelonging<T>[] belongings)
    : PlantableEnvelope(async branch =>
    {
        await branch.Save(entity);
        foreach (var belonging in belongings)
            await belonging.Of(entity)
                .Stage(branch);
    });
