using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;

namespace Apia.Tests.Seeding;

/// <summary>Blob to complete, once its parts have been planted.</summary>
public sealed class CompletedBlobSeed<TDetails>(Guid blobId)
    : PlantableEnvelope(async branch =>
    {
        var blob = await branch.Entities<IBlob<TDetails>>()
            .EntityOrThrow(blobId);
        await branch.Save<IBlob<TDetails>>(new CompletedBlob<TDetails>(blob));
    });
