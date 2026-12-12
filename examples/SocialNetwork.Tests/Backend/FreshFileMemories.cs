using SocialNetwork.Discussion.Backend;
using SocialNetwork.Membership.Backend;
using SocialNetwork.SocialGraph.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in files, each memory under a directory of its own.</summary>
public sealed class FreshFileMemories()
    : FreshMemoriesEnvelope(
        () =>
            new FileMembershipMemory(
                FreshDirectory()
            ),
        () =>
            new FileSocialGraphMemory(
                FreshDirectory()
            ),
        () =>
            new FileDiscussionMemory(
                FreshDirectory()
            )
    )
{
    /// <summary>The path of a new directory under the temporary path.</summary>
    private static string FreshDirectory() => Path.Combine(Path.GetTempPath(), $"social-network-{Guid.NewGuid():N}");
}
