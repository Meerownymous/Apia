using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Posts;

namespace SocialNetwork.Tests.Scenarios;

/// <summary>Several likes of the post that they belong to, each by a different member.</summary>
public sealed class BelongingLikes(int count)
    : BelongingEnvelope<Post>(post =>
        new Scenario(
            Enumerable.Range(0, count)
                .Select(_ =>
                    new Seed<Like>(
                        new Like(Guid.NewGuid(), Guid.NewGuid(), post.PostId)
                    )
                ).ToArray<IPlantable>()
        )
    );
