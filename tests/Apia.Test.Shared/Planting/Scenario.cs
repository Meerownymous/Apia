namespace Apia.Test.Shared.Planting;

/// <summary>Several plantables as one.</summary>
// If two entities have the same id, the later one is saved.
public sealed class Scenario(params IPlantable[] parts)
    : PlantableEnvelope(async branch =>
    {
        foreach (var part in parts)
            await part.Stage(branch);
    });
