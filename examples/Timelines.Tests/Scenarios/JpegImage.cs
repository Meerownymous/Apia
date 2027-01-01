using Apia.Memory.Blobs;
using Apia.Test.Shared.Planting;
using Timelines.UseCases.Images;

namespace Timelines.Tests.Scenarios;

/// <summary>JPEG image with an owner and raw data.</summary>
public sealed class JpegImage(Guid imageId, Guid ownerId, params byte[] raw)
    : PlantableEnvelope(() =>
        new PlantableEntity<IBlob<Image>>(
            new AsBlob<Image>(
                new Image(imageId, ownerId, "image/jpeg"),
                new GivenContent(new MemoryStream(raw))
            )
        )
    );
