using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>A post that says hello, under the given id, by the given author for the given audience.</summary>
public sealed class GreetingPost(Guid postId, Guid authorId, Audience audience, params IBelonging<Post>[] belongings)
    : PlantableEnvelope(() =>
        new Seed<Post>(
            new Post(
                postId,
                authorId,
                "Hello",
                new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc),
                audience
            ),
            belongings
        )
    )
{
    /// <summary>A post that says hello to everyone, under the given id, by a member of its own.</summary>
    public GreetingPost(Guid postId, params IBelonging<Post>[] belongings)
        : this(postId, Guid.NewGuid(), Audience.Everyone, belongings)
    {
    }
}
