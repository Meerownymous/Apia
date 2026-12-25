namespace Apia.Test.Shared.Seeding;

/// <summary>Several plantables as one.</summary>
// Of two entities with the same id, the later one is saved.
public sealed class Scenario(params IPlantable[] parts)
    : PlantableEnvelope(async branch =>
    {
        foreach (var part in parts)
            await part.Stage(branch);
    });
