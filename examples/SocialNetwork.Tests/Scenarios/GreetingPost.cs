using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>Post that says hello, with its belongings.</summary>
public sealed class GreetingPost(Guid postId, Guid authorId, Audience audience, params IBelonging<Post>[] belongings)
    : PlantableEnvelope(() =>
        new Seed<Post>(
            new GreetingPostExample(postId, authorId, audience)
                .Entity(),
            belongings
        )
    )
{
    /// <summary>Post by a new author, for everyone.</summary>
    public GreetingPost(Guid postId, params IBelonging<Post>[] belongings)
        : this(postId, Guid.NewGuid(), Audience.Everyone, belongings)
    {
    }
}
