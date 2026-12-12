using Apia.File;
using Apia.Memory;

namespace SocialNetwork.Discussion.Backend;

/// <summary>The posts with their comments and likes, kept in files under one directory.</summary>
public sealed class FileDiscussionMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new DiscussionBlueprint()
    )
);
