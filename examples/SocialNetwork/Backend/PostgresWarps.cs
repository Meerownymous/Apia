using Apia.Query;

namespace SocialNetwork.Backend;

/// <summary>
/// The warps of the feed, the like count and the follower count, which read a Postgres schema in SQL.
/// </summary>
public sealed class PostgresWarps(string connection, string schema) : WarpsEnvelope(
    new EmptyWarps()
        .With(
            new PostgresFeedWarp(connection, schema)
        ).With(
            new PostgresLikeCountWarp(connection, schema)
        ).With(
            new PostgresFollowerCountWarp(connection, schema)
        )
);
