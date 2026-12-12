using Apia.File;
using Apia.Memory;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>Who follows whom, kept in files under one directory.</summary>
public sealed class FileSocialGraphMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new SocialGraphBlueprint()
    )
);
