using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Backend;

/// <summary>A warp of <see cref="FeedQuery"/> that reads the feed in one SQL command.</summary>
public sealed class PostgresFeedWarp(string connection, string schema, ISerializer serializer)
    : AggregateWarpEnvelope<FeedQuery.Terms, Post>(
        (terms, _, scopes) =>
            Feed(
                connection,
                schema,
                serializer,
                terms.MemberId,
                new IsInScope<Follow>(scopes),
                new IsInScope<Post>(scopes)
            )
    )
{
    /// <summary>
    /// The posts by the authors the member follows, newest first, each post and follow within its scope.
    /// </summary>
    private static async IAsyncEnumerable<Post> Feed(
        string connection,
        string schema,
        ISerializer serializer,
        Guid memberId,
        ICondition<Follow> followInScope,
        ICondition<Post> postInScope
    )
    {
        // Both follows and posts are read past the recall, so each is narrowed by its own scope.
        var followIncluded = followInScope.Statement()
            .Compile();
        var postIncluded = postInScope.Statement()
            .Compile();
        foreach (var post in
            (await FollowedPosts(connection, schema, serializer, memberId))
                .Where(followedPost => followIncluded(followedPost.Follow) && postIncluded(followedPost.Post))
                .Select(followedPost => followedPost.Post)
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return post;
    }

    /// <summary>Each stored post by an author the member follows, with the follow it comes by.</summary>
    private static async Task<IReadOnlyList<(Follow Follow, Post Post)>> FollowedPosts(
        string connection,
        string schema,
        ISerializer serializer,
        Guid memberId
    )
    {
        var followedPosts = new List<(Follow Follow, Post Post)>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select f.data, p.data from {schema}.mt_doc_follow f join {schema}.mt_doc_post p "
                + "on (p.data ->> 'AuthorId')::uuid = (f.data ->> 'FollowedId')::uuid "
                + "where (f.data ->> 'FollowerId')::uuid = @member",
                database
            );
            command.Parameters.AddWithValue("member", memberId);
            await using var rows = await command.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                followedPosts.Add(
                    (
                        Entity<Follow>(serializer, rows, 0),
                        Entity<Post>(serializer, rows, 1)
                    )
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return followedPosts;
    }

    /// <summary>The entity whose JSON the column of the row holds.</summary>
    private static T Entity<T>(ISerializer serializer, NpgsqlDataReader rows, int column)
    {
        // A reader keeps one stream open at a time, so each column's stream is closed before the next one opens.
        using var json = rows.GetStream(column);
        return serializer.FromJson<T>(json);
    }
}
