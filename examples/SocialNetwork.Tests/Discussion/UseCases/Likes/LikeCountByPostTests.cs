using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Likes;

public sealed class LikeCountByPostTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsTheLikesOfThePost(IFreshMemories memories)
    {
        var discussion = new ScopedMemory(memories.Memory(), new EmptyWarps(), new DiscussionScopes());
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
        ).Plant(discussion);

        Assert.Equal(
            3,
            await new LikeCountByPost(discussion.Recall())
                .Run(new(postId))
        );
    }
}
