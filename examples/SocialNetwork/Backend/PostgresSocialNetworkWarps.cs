using Apia.Query;

namespace SocialNetwork.Backend;

/// <summary>
/// The warps of the feed, the like count and the follower count, reading the given schema of the database at the
/// connection string by statements of their own.
/// </summary>
public sealed class PostgresSocialNetworkWarps(string connection, string schema) : WarpsEnvelope(
    new EmptyWarps()
        .With(
            new PostgresFeedByMemberWarp(connection, schema)
        ).With(
            new PostgresLikeCountByPostWarp(connection, schema)
        ).With(
            new PostgresFollowerCountByMemberWarp(connection, schema)
        )
);
