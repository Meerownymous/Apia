using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="LikeCountQuery"/> that counts the likes in Postgres.
/// </summary>
public sealed class PostgresLikeCountWarp(IDocumentStore documents)
    : ProjectionWarpEnvelope<LikeCountQuery.Terms, int>(
        (terms, _, scopes) =>
            LikeCount(
                documents,
                terms.PostId,
                new IsInScope<Like>(scopes)
                    .Statement()
            )
    )
{
    /// <summary>The number of likes of the post, counted within the scope of likes.</summary>
    private static async Task<int> LikeCount(
        IDocumentStore documents,
        Guid postId,
        Expression<Func<Like, bool>> likeInScope
    ) =>
        // A scope that includes every like leaves the count to the database.
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        likeInScope.Body is ConstantExpression { Value: true }
            ? await CountOfStoredLikes(documents, postId)
            : (await LikesOfPost(documents, postId))
                .Count(likeInScope.Compile());
#pragma warning restore STRICT1022

    /// <summary>The number of stored likes of the post.</summary>
    private static async Task<int> CountOfStoredLikes(IDocumentStore documents, Guid postId)
    {
        var count = 0;
        try
        {
            await using var database = documents.Storage.Database.CreateConnection();
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select count(*)::int from {documents.Options.Schema.For<Like>()} where (data ->> 'PostId')::uuid = @post",
                database
            );
            command.Parameters.AddWithValue("post", postId);
            await using var rows = await command.ExecuteReaderAsync();
            await rows.ReadAsync();
            count = rows.GetInt32(0);
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return count;
    }

    /// <summary>The stored likes of the post.</summary>
    private static async Task<IReadOnlyList<Like>> LikesOfPost(IDocumentStore documents, Guid postId)
    {
        var likes = new List<Like>();
        try
        {
            await using var database = documents.Storage.Database.CreateConnection();
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select data from {documents.Options.Schema.For<Like>()} where (data ->> 'PostId')::uuid = @post",
                database
            );
            command.Parameters.AddWithValue("post", postId);
            await using var rows = await command.ExecuteReaderAsync();
            var serializer = documents.Options.Serializer();
            while (await rows.ReadAsync())
                likes.Add(
                    await serializer.FromJsonAsync<Like>(rows, 0)
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return likes;
    }
}
