using System.Text.Json;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="FeedByMemberQuery"/> reading the posts by the authors the member follows in one statement on
/// the given schema of the database at the connection string.
/// </summary>
public sealed class PostgresFeedByMemberWarp(string connection, string schema) : FeedByMemberQuery.WarpEnvelope(
    (memberId, _, condition) => Feed(connection, schema, memberId, condition),
    scopes => scopes.Covers<Follow>()
)
{
    /// <summary>The posts by the authors the member follows that satisfy the condition, newest first.</summary>
    private static async IAsyncEnumerable<Post> Feed(string connection, string schema, Guid memberId, ICondition<Post> condition)
    {
        foreach (var post in
            (await PostsOfFollowedAuthors(connection, schema, memberId))
                .Where(
                    condition.Statement()
                        .Compile()
                ).OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return post;
    }

    /// <summary>The posts by the authors the member follows, none where no post or no follow was ever stored.</summary>
    private static async Task<IReadOnlyList<Post>> PostsOfFollowedAuthors(string connection, string schema, Guid memberId)
    {
        var posts = new List<Post>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select p.data from {schema}.mt_doc_post p where (p.data ->> 'AuthorId')::uuid in "
                + $"(select (f.data ->> 'FollowedId')::uuid from {schema}.mt_doc_follow f "
                + "where (f.data ->> 'FollowerId')::uuid = @member)",
                database
            );
            statement.Parameters.AddWithValue("member", memberId);
            await using var rows = await statement.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                posts.Add(
                    JsonSerializer.Deserialize<Post>(
                        rows.GetString(0)
                    ) ?? throw new InvalidOperationException("A post was stored as JSON null.")
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return posts;
    }
}
