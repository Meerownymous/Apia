using Apia;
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
    public async Task Write_CountsSavedLikesIn()
    {
        var connection = ConnectionString();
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
            await KeptLikeCount(
                connection,
                schema,
                postId
            )
        );
    }

    [SkippableFact]
    public async Task Write_CountsARemovedLikeOut()
    {
        var connection = ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var postId = Guid.NewGuid();
        var likeId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(postId),
            new Seed<Like>(new(likeId, Guid.NewGuid(), postId)),
            new Seed<Like>(new(Guid.NewGuid(), Guid.NewGuid(), postId))
        ).Plant(memory);
        var branch = memory.NewBranch();
        await branch.Delete<Like>(likeId);
        await branch.CommitOrThrow();

        Assert.Equal(
            1,
            await KeptLikeCount(
                connection,
                schema,
                postId
            )
        );
    }

    [SkippableFact]
    public async Task Write_CountsALikeSavedForAnotherPostOutOfTheFormerOne()
    {
        var connection = ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresSocialNetworkMemory(connection, schema);
        var formerPostId = Guid.NewGuid();
        var likeId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        await new Scenario(
            new GreetingPost(formerPostId),
            new Seed<Like>(new(likeId, memberId, formerPostId))
        ).Plant(memory);
        var branch = memory.NewBranch();
        await branch.Save(
            new Like(likeId, memberId, Guid.NewGuid())
        );
        await branch.CommitOrThrow();

        Assert.Equal(
            0,
            await KeptLikeCount(
                connection,
                schema,
                formerPostId
            )
        );
    }

    /// <summary>
    /// The connection string in APIA_POSTGRES_CONNECTION, which skips the test where the variable is empty.
    /// </summary>
    private static string ConnectionString()
    {
        var connection = Environment.GetEnvironmentVariable("APIA_POSTGRES_CONNECTION") ?? string.Empty;
        Skip.If(connection.Length == 0, "APIA_POSTGRES_CONNECTION is not set, so no database was available to run against");
        return connection;
    }

    /// <summary>The table that keeps the like count of each post.</summary>
    private const string LIKE_COUNT_TABLE = "like_count";

    /// <summary>The like count the table keeps for the post, or none where it has no row for it.</summary>
    private static async Task<int> KeptLikeCount(string connection, string schema, Guid postId)
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using var command = new NpgsqlCommand(
            $"select coalesce((select likes from {schema}.{LIKE_COUNT_TABLE} where post_id = @post), 0)",
            database
        );
        command.Parameters.AddWithValue("post", postId);
        return await command.ExecuteScalarAsync() is int counted ? counted : 0;
    }
}
