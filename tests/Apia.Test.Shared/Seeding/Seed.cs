namespace Apia.Test.Shared.Seeding;

/// <summary>One entity together with what belongs to it, replacing whatever is stored under their ids.</summary>
public sealed class Seed<T>(T entity, params IBelonging<T>[] belongings)
    : PlantableEnvelope(async branch =>
    {
        await branch.Save(entity);
        foreach (var belonging in belongings)
            await belonging.Of(entity)
                .Stage(branch);
    });
