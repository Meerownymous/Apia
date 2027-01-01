using Apia.Test.Shared.Planting;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>Example of a post that says hello.</summary>
public sealed class GreetingPostExample(Guid postId, Guid authorId, Audience audience) : IExample<Post>
{
    /// <summary>Example with a new id.</summary>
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
