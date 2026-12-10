using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Images;

namespace Timelines.Tests.Scenarios;

/// <summary>A JPEG image of the given raw data, kept under the given id for the given owner.</summary>
public sealed class JpegImage(Guid imageId, Guid ownerId, params byte[] raw)
    : PlantableEnvelope(() =>
        new Seed<AsBlob<Image>>(
            new AsBlob<Image>(
                new Image(imageId, ownerId, "image/jpeg"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        )
    );
