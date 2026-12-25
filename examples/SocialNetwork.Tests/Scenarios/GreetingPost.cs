using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>A post that says hello, together with what belongs to it.</summary>
public sealed class GreetingPost(Guid postId, Guid authorId, Audience audience, params IBelonging<Post>[] belongings)
    : PlantableEnvelope(() =>
        new Seed<Post>(
            new GreetingPostExample(postId, authorId, audience)
                .Entity(),
            belongings
        )
    )
{
    /// <summary>A post by a new author that says hello to everyone.</summary>
    public GreetingPost(Guid postId, params IBelonging<Post>[] belongings)
        : this(postId, Guid.NewGuid(), Audience.Everyone, belongings)
    {
    }
}
