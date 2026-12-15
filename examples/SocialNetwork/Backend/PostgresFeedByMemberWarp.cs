using System.Text.Json;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="FeedByMemberQuery"/> reading the follows of the member and the posts they lead to in one
/// statement on a Postgres schema.
/// </summary>
public sealed class PostgresFeedByMemberWarp(string connection, string schema)
    : AggregateWarpEnvelope<FeedByMemberQuery.Terms, Post>(
        (terms, _, scopes) =>
            Feed(
                connection,
                schema,
                terms.MemberId,
                new IsInScope<Follow>(scopes),
                new IsInScope<Post>(scopes)
            )
    )
{
    /// <summary>The posts in their scope by the authors the member follows within the scope of follows, newest first.</summary>
    private static async IAsyncEnumerable<Post> Feed(
        string connection,
        string schema,
        Guid memberId,
        ICondition<Follow> followInScope,
        ICondition<Post> postInScope
    )
    {
        // Both follows and posts are read past the recall, so each stands within its own scope.
        var followIncluded = followInScope.Statement()
            .Compile();
        var postIncluded = postInScope.Statement()
            .Compile();
        foreach (var post in
            (await FollowedPosts(connection, schema, memberId))
                .Where(followedPost => followIncluded(followedPost.Follow) && postIncluded(followedPost.Post))
                .Select(followedPost => followedPost.Post)
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return post;
    }

    /// <summary>
    /// Each post by an author the member follows, beside the follow it comes by, none where no post or no follow was
    /// ever stored.
    /// </summary>
    private static async Task<IReadOnlyList<(Follow Follow, Post Post)>> FollowedPosts(
        string connection,
        string schema,
        Guid memberId
    )
    {
        var followedPosts = new List<(Follow Follow, Post Post)>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select f.data, p.data from {schema}.mt_doc_follow f join {schema}.mt_doc_post p "
                + "on (p.data ->> 'AuthorId')::uuid = (f.data ->> 'FollowedId')::uuid "
                + "where (f.data ->> 'FollowerId')::uuid = @member",
                database
            );
            statement.Parameters.AddWithValue("member", memberId);
            await using var rows = await statement.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                followedPosts.Add(
                    (
                        JsonSerializer.Deserialize<Follow>(
                            rows.GetString(0)
                        ) ?? throw new InvalidOperationException("A follow was stored as JSON null."),
                        JsonSerializer.Deserialize<Post>(
                            rows.GetString(1)
                        ) ?? throw new InvalidOperationException("A post was stored as JSON null.")
                    )
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return followedPosts;
    }
}
