using SocialNetwork.Discussion.Backend;
using SocialNetwork.Membership.Backend;
using SocialNetwork.SocialGraph.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network, kept in the process.</summary>
public sealed class FreshRamMemories()
    : FreshMemoriesEnvelope(
        () => new RamMembershipMemory(),
        () => new RamSocialGraphMemory(),
        () => new RamDiscussionMemory()
    );
