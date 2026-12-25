using Apia.Query;
using Marten;

namespace SocialNetwork.Memory.Postgres;

/// <summary>The warps of the social network for Postgres, which is only the one for the feed.</summary>
public sealed class PostgresWarps(IDocumentStore documents) : WarpsEnvelope(
    new EmptyWarps()
        .With(
            new PostgresFeedWarp(documents)
        )
);
