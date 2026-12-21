using Apia.Query;
using Marten;

namespace SocialNetwork.Backend;

/// <summary>
/// The warps of the feed, the like count and the follower count, which read a Postgres schema in SQL.
/// </summary>
public sealed class PostgresWarps : WarpsEnvelope
{
    /// <summary>The warps over the schema, which read each entity through the serializer that Marten brings.</summary>
    public PostgresWarps(string connection, string schema)
        : this(
            connection,
            schema,
            // The memory leaves Marten its default serializer, so the options of a new store bring the same one.
            new StoreOptions()
                .Serializer()
        )
    {
    }

    /// <summary>The warps over the schema, which read each entity through the serializer.</summary>
    public PostgresWarps(string connection, string schema, ISerializer serializer)
        : base(
            new EmptyWarps()
                .With(
                    new PostgresFeedWarp(connection, schema, serializer)
                ).With(
                    new PostgresLikeCountWarp(connection, schema, serializer)
                ).With(
                    new PostgresFollowerCountWarp(connection, schema, serializer)
                )
        )
    {
    }
}
