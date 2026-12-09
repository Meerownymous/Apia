using Apia.Blobs;
using Apia.File;
using Apia.Memory;
using Apia.Query;
using Timelines.UseCases.Photos;

namespace Timelines.Backend;

/// <summary>The timelines kept in files under one directory, their photos in its <c>contents</c>.</summary>
public sealed class FileTimelineMemory(string directory) : MemoryEnvelope(
    new BlobMemory<Photo>(
        new FileContents(
            Path.Combine(directory, "contents")
        ),
        new EmptyWarps(),
        new FileMemory(directory, new TimelineIdentities(), new EmptyWarps())
    )
);
