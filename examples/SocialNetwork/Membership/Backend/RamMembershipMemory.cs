using Apia.Memory;
using Apia.Ram;

namespace SocialNetwork.Membership.Backend;

/// <summary>The members kept in the process.</summary>
public sealed class RamMembershipMemory() : MemoryEnvelope(
    new RamMemory(
        new MembershipBlueprint()
    )
);
