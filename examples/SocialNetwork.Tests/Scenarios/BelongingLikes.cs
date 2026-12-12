using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>As many likes of a post as the given count, each by a member of its own.</summary>
public sealed class BelongingLikes(int count)
    : BelongingEnvelope<Post>(post =>
        new Scenario(
            Enumerable.Range(0, count)
                .Select(_ =>
                    new Seed<Like>(
                        new Like(Guid.NewGuid(), Guid.NewGuid(), post.PostId)
                    )
                )
                .ToArray<IPlantable>()
        )
    );
