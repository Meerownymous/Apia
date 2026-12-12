using Apia.File;
using Apia.Memory;

namespace SocialNetwork.Backend;

/// <summary>The social network kept in files under one directory.</summary>
public sealed class FileSocialNetworkMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new SocialNetworkBlueprint()
    )
);
