using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>A post that says hello, by its author for its audience.</summary>
public sealed class GreetingPostExample(Guid postId, Guid authorId, Audience audience) : IExample<Post>
{
    /// <summary>A post that says hello, under an id of its own.</summary>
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
