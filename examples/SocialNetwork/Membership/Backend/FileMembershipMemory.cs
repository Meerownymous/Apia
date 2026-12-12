using Apia.File;
using Apia.Memory;

namespace SocialNetwork.Membership.Backend;

/// <summary>The members kept in files under one directory.</summary>
public sealed class FileMembershipMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new MembershipBlueprint()
    )
);
