using Apia.Query;
using Marten;

namespace SocialNetwork.Memory.Postgres;

/// <summary>Warps of the social network for Postgres, where only the feed has one.</summary>
public sealed class PostgresWarps(IDocumentStore documents) : WarpsEnvelope(
    new PostgresFeedWarp(documents)
        .AsWarps()
);
