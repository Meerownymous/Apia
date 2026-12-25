using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;

namespace Apia.Tests.Seeding;

/// <summary>A blob to plant, with the given details and raw data.</summary>
public sealed class BlobSeed<TDetails>(TDetails details, byte[] rawData)
    : PlantableEnvelope(branch =>
        branch.Save<IBlob<TDetails>>(
            new AsBlob<TDetails>(
                details,
                new GivenContent(
                    new MemoryStream(rawData)
                )
            )
        )
    );
