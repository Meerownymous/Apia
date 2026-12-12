using Apia;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Test.Shared.Seeding;
using OneOf;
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

public sealed class PostgresSocialNetworkWarpsTests
{
    [SkippableFact]
    public async Task Results_AnswerTheFeedQuery_WhenRunInTheDiscussion()
    {
        var connection = Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var adaId = Guid.NewGuid();
        var graceId = Guid.NewGuid();
        await new Scenario(
            new Seed<Follow>(new(Guid.NewGuid(), adaId, graceId)),
            new GreetingPost(Guid.NewGuid(), graceId, Audience.Followers)
        ).Plant(memory);
        var answeredQueryNames = new List<string>();
        await memory.ScopedUseCase(
            new AnsweredQueryNotingWarps(
                new PostgresSocialNetworkWarps(connection, schema),
                answeredQueryNames
            ),
            wish => wish.MemberId,
            discussion => new FeedByMember(discussion.Recall())
        ).Run(new(adaId));

        Assert.Equal([nameof(FeedByMemberQuery)], answeredQueryNames);
    }

    [SkippableFact]
    public async Task Result_AnswersTheLikeCountQuery_WhenRunInTheDiscussion()
    {
        var connection = Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var postId = Guid.NewGuid();
        await new GreetingPost(
            postId,
            new BelongingLikes(2)
        ).Plant(memory);
        var answeredQueryNames = new List<string>();
        await memory.ScopedUseCase(
            new AnsweredQueryNotingWarps(
                new PostgresSocialNetworkWarps(connection, schema),
                answeredQueryNames
            ),
            wish => wish.MemberId,
            discussion => new LikeCountByPost(discussion.Recall())
        ).Run(new(Guid.NewGuid(), postId));

        Assert.Equal([nameof(LikeCountByPostQuery)], answeredQueryNames);
    }

    [SkippableFact]
    public async Task Result_AnswersTheFollowerCountQuery_WhenRunInTheSocialGraph()
    {
        var connection = Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var adaId = Guid.NewGuid();
        await new Seed<Follow>(new(Guid.NewGuid(), Guid.NewGuid(), adaId))
            .Plant(memory);
        var answeredQueryNames = new List<string>();
        await new FollowerCountByMember(
            new ScopedMemory(
                memory,
                new AnsweredQueryNotingWarps(
                    new PostgresSocialNetworkWarps(connection, schema),
                    answeredQueryNames
                ),
                new SocialGraphScopes()
            ).Recall()
        ).Run(new(adaId));

        Assert.Equal([nameof(FollowerCountByMemberQuery)], answeredQueryNames);
    }

    /// <summary>The connection string APIA_POSTGRES_CONNECTION holds, a SkipException where it holds none.</summary>
    private static string Connection()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against");
        return connection;
    }

    /// <summary>The given warps, noting the name of each query one of them answers.</summary>
    private sealed class AnsweredQueryNotingWarps(IWarps inner, ICollection<string> answeredQueryNames) : IWarps
    {
        public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
            inner.Results(query, recall, condition)
                .Match(
                    results =>
                    {
                        answeredQueryNames.Add(query.GetType().Name);
                        return OneOf<IAsyncEnumerable<T>, None>.FromT0(results);
                    },
                    none => none
                );

        public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
            inner.Result(query, recall)
                .Match(
                    result =>
                    {
                        answeredQueryNames.Add(query.GetType().Name);
                        return OneOf<Task<T>, None>.FromT0(result);
                    },
                    none => none
                );

        public bool Bypasses<T>(IAggregateQuery<T> query, IScopes scopes) => inner.Bypasses(query, scopes);

        public bool Bypasses<T>(IProjectionQuery<T> query, IScopes scopes) => inner.Bypasses(query, scopes);
    }
}
