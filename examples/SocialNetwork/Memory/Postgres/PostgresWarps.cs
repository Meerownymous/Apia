using Apia.Query;
using Marten;

namespace SocialNetwork.Memory.Postgres;

/// <summary>Warps of the social network for Postgres: only the feed has one.</summary>
public sealed class PostgresWarps(IDocumentStore documents) : WarpsEnvelope(
    new EmptyWarps()
        .With(
            new PostgresFeedWarp(documents)
        )
);
