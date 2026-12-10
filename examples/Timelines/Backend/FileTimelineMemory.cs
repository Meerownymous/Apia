using Apia.File;
using Apia.Memory;

namespace Timelines.Backend;

/// <summary>The timelines kept in files under one directory, their pictures in its <c>contents</c>.</summary>
public sealed class FileTimelineMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new TimelineBlueprint(
            new FileContents(
                Path.Combine(directory, "contents")
            )
        )
    )
);
