namespace Apia.Test.Shared.Seeding;

/// <summary>Several entities of one kind, replacing whatever is stored under their ids.</summary>
public sealed class Seeds<T>(params T[] entities)
    : PlantableEnvelope(async branch =>
    {
        foreach (var entity in entities)
            await branch.Save(entity);
    });
