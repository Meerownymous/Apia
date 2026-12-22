using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using SocialNetwork.Backend;
using SocialNetwork.Discussion;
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
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var answeredQueryNames = new List<string>();
        var memory = new PostgresSocialNetworkMemory(
            connection,
            schema,
            new AnsweredQueryNotingWarps(
                new PostgresWarps(connection, schema),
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
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var answeredQueryNames = new List<string>();
        var memory = new PostgresSocialNetworkMemory(
            connection,
            schema,
            new AnsweredQueryNotingWarps(
                new PostgresWarps(connection, schema),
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
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var answeredQueryNames = new List<string>();
        var memory = new PostgresSocialNetworkMemory(
            connection,
            schema,
            new AnsweredQueryNotingWarps(
                new PostgresWarps(connection, schema),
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
}
