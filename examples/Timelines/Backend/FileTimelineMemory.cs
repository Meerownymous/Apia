using Apia.File;
using Apia.Memory;
using Apia.Query;
using Timelines.Identity;

namespace Timelines.Backend;

/// <summary>The timelines kept in files under one directory.</summary>
public sealed class FileTimelineMemory(string directory) : MemoryEnvelope(
    new FileMemory(directory, new TimelineIdentities(), new EmptyWarps())
);
