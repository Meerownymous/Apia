using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.Memory;
using SocialNetwork.Memory.Postgres;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Memory.Postgres;

public sealed class PostgresWarpsTests
{
    [SkippableFact]
    public async Task Results_AnswerTheFeedQuery_WhenRunInTheDiscussion()
    {
        var answeredQueryNames = new List<string>();
        var memory = new PostgresMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new AnsweredQueryNotingWarps(
                    new PostgresWarps(documents),
                    answeredQueryNames
                ),
            new SocialNetworkBlueprint()
        );
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new GreetingPost(Guid.NewGuid(), graceId, Audience.Followers)
        ).Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new FeedByMember(discussion.Recall())
        ).Run(new(adaId));

        Assert.Equal([nameof(FeedQuery)], answeredQueryNames);
    }

    [SkippableFact]
    public async Task Results_StayWithinTheScopes_OfFollowsAndPosts()
    {
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var alanId = Guid.NewGuid();
        var visiblePostId = Guid.NewGuid();
        var memory = new PostgresMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            documents => new PostgresWarps(documents),
            new SocialNetworkBlueprint()
        );
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new Seed<Follow>(new(Guid.NewGuid(), adaId, alanId)),
            new GreetingPost(visiblePostId, graceId, Audience.Everyone),
            new GreetingPost(Guid.NewGuid(), graceId, Audience.Followers),
            new GreetingPost(Guid.NewGuid(), alanId, Audience.Everyone)
        ).Plant(memory);

        Assert.Equal(
            [visiblePostId],
            await memory.Scoped(
                new EntityScopes<Follow>(follow => follow.FollowedId == graceId)
            ).Scoped(
                new EntityScopes<Post>(post => post.Audience == Audience.Everyone)
            ).Recall()
                .Aggregate(
                    new FeedQuery(adaId)
                ).Select(post => post.PostId)
                .ToListAsync()
        );
    }

    [SkippableFact]
    public async Task Results_GiveAPostOnce_WhereTheMemberFollowsItsAuthorTwice()
    {
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        var memory = new PostgresMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            documents => new PostgresWarps(documents),
            new SocialNetworkBlueprint()
        );
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new GreetingPost(Guid.NewGuid(), graceId, Audience.Everyone)
        ).Plant(memory);

        Assert.Single(
            await memory.Recall()
                .Aggregate(
                    new FeedQuery(adaId)
                ).ToListAsync()
        );
    }
}
