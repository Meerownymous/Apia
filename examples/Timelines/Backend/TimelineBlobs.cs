using Apia.Blobs;
using Timelines.UseCases.Photos;

namespace Timelines.Backend;

/// <summary>The blob types of the timelines, shared by every backend: the photos of photo posts.</summary>
public sealed class TimelineBlobs() : BlobsEnvelope(
    new EmptyBlobs()
        .With<Photo>()
);
