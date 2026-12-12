using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Videos;

namespace Timelines.Tests.Scenarios;

/// <summary>An MP4 video of the given raw data, kept under the given id for the given owner.</summary>
public sealed class Mp4Video(Guid videoId, Guid ownerId, params byte[] raw)
    : PlantableEnvelope(() =>
        new Seed<AsBlob<Video>>(
            new AsBlob<Video>(
                new Video(videoId, ownerId, "video/mp4"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        )
    );
