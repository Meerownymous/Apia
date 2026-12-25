using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>An example of a post that says hello.</summary>
public sealed class GreetingPostExample(Guid postId, Guid authorId, Audience audience) : IExample<Post>
{
    /// <summary>A post that says hello, with a new id.</summary>
    public GreetingPostExample(Guid authorId, Audience audience) : this(Guid.NewGuid(), authorId, audience)
    {
    }

    public Post Entity() =>
        new(
            postId,
            authorId,
            "Hello",
            new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            audience
        );
}
