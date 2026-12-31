using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;

namespace Apia.Tests.Seeding;

/// <summary>Piece of a blob to plant, from this byte on.</summary>
public sealed class PieceSeed<TDetails>(TDetails details, byte[] rawData, long from, long sizeBytes)
    : PlantableEnvelope(branch =>
        branch.Save<IBlob<TDetails>>(
            new AsBlob<TDetails>(
                details,
                new PartialContent(new MemoryStream(rawData), from, sizeBytes)
            )
        )
    );
