using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Backend;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Discussion.UseCases.Posts;

public sealed class FeedByMemberTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsThePostsOfEveryoneTheMemberFollows_NewestFirst(IFreshMemories memories)
    {
        var socialGraph = memories.SocialGraph();
        var discussion = memories.Discussion();
        var oldest = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var between = new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc);
        var newest = new DateTime(2026, 1, 3, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var linusId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new Seed<Follow>(new(Guid.NewGuid(), adaId, linusId))
        )
            .Plant(socialGraph);
        await new Scenario(
            new Seed<Post>(new(Guid.NewGuid(), graceId, "oldest", oldest)),
            new Seed<Post>(new(Guid.NewGuid(), graceId, "newest", newest)),
            new Seed<Post>(new(Guid.NewGuid(), linusId, "between", between))
        )
            .Plant(discussion);

        Assert.Equal(
            ["newest", "between", "oldest"],
            (
                await new FeedByMember(socialGraph.Recall(), discussion.Recall())
                    .Run(new(adaId))
            )
                .Select(post => post.Text)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutThePostsOfEveryoneElse(IFreshMemories memories)
    {
        var socialGraph = memories.SocialGraph();
        var discussion = memories.Discussion();
        var noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var adaId = Guid.NewGuid();
        var followerId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, Guid.NewGuid())),
            new Seed<Follow>(new(Guid.NewGuid(), followerId, adaId))
        )
            .Plant(socialGraph);
        await new Scenario(
            new Seed<Post>(new(Guid.NewGuid(), adaId, "by the member", noon)),
            new Seed<Post>(new(Guid.NewGuid(), followerId, "by a follower", noon)),
            new Seed<Post>(new(Guid.NewGuid(), Guid.NewGuid(), "by a stranger", noon))
        )
            .Plant(discussion);

        Assert.Empty(
            await new FeedByMember(socialGraph.Recall(), discussion.Recall())
                .Run(new(adaId))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsNothing_WhenTheMemberFollowsNobody(IFreshMemories memories)
    {
        var discussion = memories.Discussion();
        await new GreetingPost(Guid.NewGuid())
            .Plant(discussion);

        Assert.Empty(
            await new FeedByMember(
                memories.SocialGraph()
                    .Recall(),
                discussion.Recall()
            )
                .Run(new(Guid.NewGuid()))
        );
    }
}
