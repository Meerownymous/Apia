using Apia.Memory.Blobs;
using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Videos;

namespace Timelines.Tests.Scenarios;

/// <summary>An MP4 video with an owner and the given raw data.</summary>
public sealed class Mp4Video(Guid videoId, Guid ownerId, params byte[] raw)
    : PlantableEnvelope(() =>
        new Seed<IBlob<Video>>(
            new AsBlob<Video>(
                new Video(videoId, ownerId, "video/mp4"),
                new GivenContent(
                    new MemoryStream(raw)
                )
            )
        )
    );
