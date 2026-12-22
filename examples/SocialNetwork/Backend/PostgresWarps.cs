using Apia.Query;
using Marten;

namespace SocialNetwork.Backend;

/// <summary>
/// The warps of the feed, the like count and the follower count, which read the tables of a Marten store in SQL.
/// </summary>
public sealed class PostgresWarps(IDocumentStore documents) : WarpsEnvelope(
    new EmptyWarps()
        .With(
            new PostgresFeedWarp(documents)
        ).With(
            new PostgresLikeCountWarp(documents)
        ).With(
            new PostgresFollowerCountWarp(documents)
        )
);
