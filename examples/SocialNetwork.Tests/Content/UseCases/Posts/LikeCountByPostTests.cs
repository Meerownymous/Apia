using Apia.Test.Shared.Seeding;
using SocialNetwork.Content.UseCases.Posts.LikeCount;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Content.UseCases.Posts;

public sealed class LikeCountByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsTheLikesOfThePost(IFreshMemories memories)
    {
        var content = memories.Content();
        var postId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(
                postId,
                new BelongingLikes(3)
            ),
            new GreetingPost(
                Guid.NewGuid(),
                new BelongingLikes(2)
            )
        )
            .Plant(content);

        Assert.Equal(
            3,
            await new LikeCountByPost(content.Recall())
                .Run(new(postId))
        );
    }
}
