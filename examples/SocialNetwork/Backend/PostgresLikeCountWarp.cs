using Apia.Postgres;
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
            new PostgresNumber(
                documents,
                new ScopedPostgresRows<Like>(documents, scopes),
                likes => $"select count(*)::int from {likes} l where l.member_post_id = @post",
                new NpgsqlParameter("post", terms.PostId)
            ).Value()
    );
