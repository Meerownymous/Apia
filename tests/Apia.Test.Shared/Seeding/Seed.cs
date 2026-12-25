namespace Apia.Test.Shared.Seeding;

/// <summary>One entity to plant, together with what belongs to it.</summary>
// It replaces a stored entity with the same id.
public sealed class Seed<T>(T entity, params IBelonging<T>[] belongings)
    : PlantableEnvelope(async branch =>
    {
        await branch.Save(entity);
        foreach (var belonging in belongings)
            await belonging.Of(entity)
                .Stage(branch);
    });
