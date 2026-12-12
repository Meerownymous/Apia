using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>A post that says hello, under the given id.</summary>
public sealed class GreetingPost(Guid postId, params IBelonging<Post>[] belongings)
    : PlantableEnvelope(() =>
        new Seed<Post>(
            new Post(
                postId,
                Guid.NewGuid(),
                "Hello",
                new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)
            ),
            belongings
        )
    );
