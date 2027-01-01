using Apia.Memory.Blobs;
using Apia.Test.Shared.Planting;

namespace Apia.Tests.Planting;

/// <summary>Piece of a blob to plant, from this byte on.</summary>
public sealed class PlantablePiece<TDetails>(TDetails details, byte[] rawData, long from, long sizeBytes)
    : PlantableEnvelope(branch =>
        branch.Save<IBlob<TDetails>>(
            new AsBlob<TDetails>(
                details,
                new PartialContent(new MemoryStream(rawData), from, sizeBytes)
            )
        )
    );
