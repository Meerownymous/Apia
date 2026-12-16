namespace Apia.Test.Shared.Seeding;

/// <summary>Several plantables as one; of two entities under one id the later one is saved.</summary>
public sealed class Scenario(params IPlantable[] parts)
    : PlantableEnvelope(async branch =>
    {
        foreach (var part in parts)
            await part.Stage(branch);
    });
