using Apia.Query;
using Marten;

namespace SocialNetwork.Backend;

/// <summary>The warp of the feed, which reads the tables of a Marten store in SQL.</summary>
public sealed class PostgresWarps(IDocumentStore documents) : WarpsEnvelope(
    new EmptyWarps()
        .With(
            new PostgresFeedWarp(documents)
        )
);
