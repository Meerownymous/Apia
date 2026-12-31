using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;

namespace Apia.Tests.Seeding;

/// <summary>Part to plant into the open upload of a blob.</summary>
public sealed class ArrivedPartSeed<TDetails>(Guid blobId, int part, byte[] raw)
    : PlantableEnvelope(async branch =>
    {
        var blob = await branch.Entities<IBlob<TDetails>>()
            .EntityOrThrow(blobId);
        await blob.WritePart(
            part,
            new MemoryStream(raw)
        );
    });
