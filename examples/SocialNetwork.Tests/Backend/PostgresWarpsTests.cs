using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Backend;
using SocialNetwork.Discussion;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Backend;

public sealed class PostgresWarpsTests
{
    [SkippableFact]
    public async Task Results_AnswerTheFeedQuery_WhenRunInTheDiscussion()
    {
        var answeredQueryNames = new List<string>();
        var memory = new PostgresSocialNetworkMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new AnsweredQueryNotingWarps(
                    new PostgresWarps(documents),
                    answeredQueryNames
                )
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
    public async Task Result_AnswersTheLikeCountQuery_WhenRunInTheDiscussion()
    {
        var answeredQueryNames = new List<string>();
        var memory = new PostgresSocialNetworkMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new AnsweredQueryNotingWarps(
                    new PostgresWarps(documents),
                    answeredQueryNames
                )
        );
        var postId = Guid.NewGuid();
        await new GreetingPost(
            postId,
            new BelongingLikes(2)
        ).Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.MemberId,
            discussion => new LikeCountByPost(discussion.Recall())
        ).Run(new(Guid.NewGuid(), postId));

        Assert.Equal([nameof(LikeCountQuery)], answeredQueryNames);
    }

    [SkippableFact]
    public async Task Result_AnswersTheFollowerCountQuery_WhenRunInTheSocialGraph()
    {
        var answeredQueryNames = new List<string>();
        var memory = new PostgresSocialNetworkMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}",
            documents =>
                new AnsweredQueryNotingWarps(
                    new PostgresWarps(documents),
                    answeredQueryNames
                )
        );
        var adaId = Guid.NewGuid();
        await new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId))
            .Plant(memory);
        await new FollowerCountByMember(
            memory.Scoped(new SocialGraphScopes())
                .Recall()
        ).Run(new(adaId));

        Assert.Equal([nameof(FollowerCountQuery)], answeredQueryNames);
    }

    [SkippableFact]
    public async Task Result_CountsTheLikesWithinTheScope_WhereItNarrows()
    {
        var adaId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var memory = new PostgresSocialNetworkMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}"
        );
        await new Scenario(
            new Seed<Like>(new(Guid.NewGuid(), adaId, otherId)),
            new Seed<Like>(new(Guid.NewGuid(), Guid.NewGuid(), otherId))
        ).Plant(memory);

        Assert.Equal(
            1,
            await memory.Scoped(
                new OwnerScopes<Like>(like => like.MemberId, adaId)
            ).Recall()
                .Projection(
                    new LikeCountQuery(otherId)
                )
        );
    }

    [SkippableFact]
    public async Task Result_CountsTheFollowersWithinTheScope_WhereItNarrows()
    {
        var adaId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var memory = new PostgresSocialNetworkMemory(
            new PostgresServer()
                .ConnectionString(),
            $"apia_{Guid.NewGuid():N}"
        );
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, otherId)),
            new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), otherId))
        ).Plant(memory);

        Assert.Equal(
            1,
            await memory.Scoped(
                new OwnerScopes<Follow>(follow => follow.FollowerId, adaId)
            ).Recall()
                .Projection(
                    new FollowerCountQuery(otherId)
                )
        );
    }

    [SkippableFact]
    public async Task Result_CountsTheLikes_WhereThePoolHoldsOneConnection()
    {
        var schema = $"apia_{Guid.NewGuid():N}";
        var postId = Guid.NewGuid();
        await new Seed<Like>(new(Guid.NewGuid(), Guid.NewGuid(), postId))
            .Plant(
                new PostgresSocialNetworkMemory(
                    new PostgresServer()
                        .ConnectionString(),
                    schema
                )
            );

        Assert.Equal(
            1,
            await new PostgresSocialNetworkMemory(
                $"{new PostgresServer().ConnectionString()};Maximum Pool Size=1;Timeout=3",
                schema
            ).Recall()
                .Projection(
                    new LikeCountQuery(postId)
                )
        );
    }

    [SkippableFact]
    public async Task Result_CountsTheFollowers_WhereThePoolHoldsOneConnection()
    {
        var schema = $"apia_{Guid.NewGuid():N}";
        var memberId = Guid.NewGuid();
        await new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), memberId))
            .Plant(
                new PostgresSocialNetworkMemory(
                    new PostgresServer()
                        .ConnectionString(),
                    schema
                )
            );

        Assert.Equal(
            1,
            await new PostgresSocialNetworkMemory(
                $"{new PostgresServer().ConnectionString()};Maximum Pool Size=1;Timeout=3",
                schema
            ).Recall()
                .Projection(
                    new FollowerCountQuery(memberId)
                )
        );
    }
}
