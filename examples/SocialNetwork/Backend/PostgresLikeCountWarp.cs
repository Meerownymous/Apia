using Apia.Memory.Scope;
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
            new ScopeNarrowing<Like>(scopes)
                .Condition()
                .Match(
                    likeInScope =>
                        LikeCount(
                            documents,
                            new PostgresRows<Like>(documents, likeInScope),
                            terms.PostId
                        ),
                    _ =>
                        LikeCount(
                            documents,
                            new AllPostgresRows<Like>(documents),
                            terms.PostId
                        )
                )
    )
{
    /// <summary>The number of likes of the post among the likes.</summary>
    private static async Task<int> LikeCount(IDocumentStore documents, IRows likes, Guid postId)
    {
        await using var database = documents.Storage.Database.CreateConnection();
        await using var command = database.CreateCommand();
        command.CommandText =
            $"select count(*)::int from {await likes.Source(command.Parameters)} l where l.member_post_id = @post";
        command.Parameters.AddWithValue("post", postId);
        // The source may take a connection of its own, so this one opens after it.
        await database.OpenAsync();
        await using var rows = await command.ExecuteReaderAsync();
        await rows.ReadAsync();
        return rows.GetInt32(0);
    }
}
