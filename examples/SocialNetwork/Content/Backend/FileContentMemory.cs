using Apia.File;
using Apia.Memory;

namespace SocialNetwork.Content.Backend;

/// <summary>The posts with their comments and likes, kept in files under one directory.</summary>
public sealed class FileContentMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new ContentBlueprint()
    )
);
