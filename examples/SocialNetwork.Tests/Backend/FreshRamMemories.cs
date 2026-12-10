using SocialNetwork.Content.Backend;
using SocialNetwork.Membership.Backend;
using SocialNetwork.SocialGraph.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in process.</summary>
public sealed class FreshRamMemories()
    : FreshMemoriesEnvelope(
        () => new RamMembershipMemory(),
        () => new RamSocialGraphMemory(),
        () => new RamContentMemory()
    );
