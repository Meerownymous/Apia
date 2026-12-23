using Apia.Postgres;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Posts;
using SocialNetwork.Discussion.UseCases.Posts.Feed;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Memory.Postgres;

/// <summary>A warp of <see cref="FeedQuery"/> that reads the feed in one statement.</summary>
public sealed class PostgresFeedWarp(IDocumentStore documents)
    : AggregateWarpEnvelope<FeedQuery.Terms, Post>(
        (terms, _, scopes) =>
            new PostgresResults<Post>(
                documents,
                new ScopedPostgresRows<Follow>(documents, scopes),
                new ScopedPostgresRows<Post>(documents, scopes),
                (follows, posts) =>
                    $"select p.data from {posts} p where p.member_author_id in "
                    + $"(select f.member_followed_id from {follows} f where f.member_follower_id = @member)",
                new NpgsqlParameter("member", terms.MemberId)
            )
                // Postgres keeps no column of a time, and the text of one sorts otherwise.
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
    );
