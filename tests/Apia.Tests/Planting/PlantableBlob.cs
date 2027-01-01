using Apia.Memory.Blobs;
using Apia.Test.Shared.Planting;

namespace Apia.Tests.Planting;

/// <summary>Blob to plant, with details and raw data.</summary>
public sealed class PlantableBlob<TDetails>(TDetails details, byte[] rawData)
    : PlantableEnvelope(branch =>
        branch.SaveBlob(
            details,
            new MemoryStream(rawData)
        )
    );
