using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Test.Shared.Seeding;
using Npgsql;
using SocialNetwork.Backend;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Tests.Scenarios;
using Xunit;

namespace SocialNetwork.Tests.Backend;

public sealed class LikeCountingStoreTests
{
    [SkippableFact]
    public async Task Write_KeepsTheLikeCountOfThePost()
    {
        var connection = Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var postId = Guid.NewGuid();
        await new GreetingPost(
            postId,
            new BelongingLikes(3)
        ).Plant(
            new PostgresSocialNetworkMemory(connection, schema)
        );

        Assert.Equal(
            3,
            await LikeCount(
                connection,
                schema,
                postId
            )
        );
    }

    [SkippableFact]
    public async Task Write_CountsARemovedLikeOut()
    {
        var connection = Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var postId = Guid.NewGuid();
        var likeId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new Seed<Like>(new(likeId, Guid.NewGuid(), postId)),
            new Seed<Like>(new(Guid.NewGuid(), Guid.NewGuid(), postId))
        ).Plant(memory);
        var branch = memory.Branches()
            .Branch();
        await branch.Delete<Like>(likeId);
        await branch.Commit();

        Assert.Equal(
            1,
            await LikeCount(
                connection,
                schema,
                postId
            )
        );
    }

    [SkippableFact]
    public async Task Write_CountsALikeSavedForAnotherPostOutOfTheFormerOne()
    {
        var connection = Connection();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var formerPostId = Guid.NewGuid();
        var likeId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(formerPostId),
            new Seed<Like>(new(likeId, memberId, formerPostId))
        ).Plant(memory);
        var branch = memory.Branches()
            .Branch();
        await branch.Save(
            new Like(likeId, memberId, Guid.NewGuid())
        );
        await branch.Commit();

        Assert.Equal(
            0,
            await LikeCount(
                connection,
                schema,
                formerPostId
            )
        );
    }

    /// <summary>The connection string APIA_POSTGRES_CONNECTION holds, a SkipException where it holds none.</summary>
    private static string Connection()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against");
        return connection;
    }

    /// <summary>The table that keeps the like count of each post.</summary>
    private const string LIKE_COUNT_TABLE = "like_count";

    /// <summary>The like count of the post that the table of the schema keeps, none where it keeps no row of it.</summary>
    private static async Task<int> LikeCount(string connection, string schema, Guid postId)
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using var statement = new NpgsqlCommand(
            $"select coalesce((select likes from {schema}.{LIKE_COUNT_TABLE} where post_id = @post), 0)",
            database
        );
        statement.Parameters.AddWithValue("post", postId);
        return await statement.ExecuteScalarAsync() is int counted ? counted : 0;
    }
}
