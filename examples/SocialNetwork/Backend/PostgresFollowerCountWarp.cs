using Apia.Postgres;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

namespace SocialNetwork.Backend;

/// <summary>A warp of <see cref="FollowerCountQuery"/> that counts the followers in Postgres.</summary>
public sealed class PostgresFollowerCountWarp(IDocumentStore documents)
    : ProjectionWarpEnvelope<FollowerCountQuery.Terms, int>(
        (terms, _, scopes) =>
            new PostgresNumber(
                documents,
                new ScopedPostgresRows<Follow>(documents, scopes),
                follows => $"select count(*)::int from {follows} f where f.member_followed_id = @member",
                new NpgsqlParameter("member", terms.MemberId)
            ).Value()
    );
