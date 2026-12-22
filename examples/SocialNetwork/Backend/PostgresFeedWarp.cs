using System.Text.Json;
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
public sealed class PostgresFeedWarp(IDocumentStore documents)
    : AggregateWarpEnvelope<FeedQuery.Terms, Post>(
        (terms, _, scopes) =>
            Feed(
                documents,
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
        IDocumentStore documents,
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
            (await FollowedPosts(documents, memberId))
                .Where(followedPost => followIncluded(followedPost.Follow) && postIncluded(followedPost.Post))
                .Select(followedPost => followedPost.Post)
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return post;
    }

    /// <summary>Each stored post by an author the member follows, with the follow it comes by.</summary>
    private static async Task<IReadOnlyList<(Follow Follow, Post Post)>> FollowedPosts(
        IDocumentStore documents,
        Guid memberId
    )
    {
        var followedPosts = new List<(Follow Follow, Post Post)>();
        try
        {
            await using var database = documents.Storage.Database.CreateConnection();
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select f.data, p.data from {documents.Options.Schema.For<Follow>()} f join {documents.Options.Schema.For<Post>()} p "
                + "on (p.data ->> 'AuthorId')::uuid = (f.data ->> 'FollowedId')::uuid "
                + "where (f.data ->> 'FollowerId')::uuid = @member",
                database
            );
            command.Parameters.AddWithValue("member", memberId);
            await using var rows = await command.ExecuteReaderAsync();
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
