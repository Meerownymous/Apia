using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;

namespace Apia.Tests.Seeding;

/// <summary>Blob to plant, whose raw data is still awaited.</summary>
public sealed class AwaitedBlobSeed<TDetails>(TDetails details, long sizeBytes, int partBytes)
    : PlantableEnvelope(branch =>
        branch.Save<IBlob<TDetails>>(
            new AsBlob<TDetails>(
                details,
                new AwaitedContent(sizeBytes, partBytes)
            )
        )
    );
