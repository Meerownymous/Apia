using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using JasperFx;
using Marten;
using Npgsql;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.Backend;

/// <summary>The timelines kept in a Postgres schema, committing as widely as the connection pool carries.</summary>
public sealed class PostgresTimelineMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        DocumentStore.For(options =>
        {
            options.Connection(
                new NpgsqlConnectionStringBuilder(connection)
                {
                    MaxPoolSize = Pool,
                    ConnectionIdleLifetime = 1,
                    ConnectionPruningInterval = 1,
                    MaxAutoPrepare = 32
                }.ConnectionString
            );
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = schema;
            options.Schema.For<Timeline>()
                .Identity(timeline => timeline.TimelineId);
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
            options.Schema.For<Tag>()
                .Identity(tag => tag.TagId);
        }),
        new TimelineIdentities(),
        new EmptyWarps(),
        new TimelineBlobs(),
        new ProcessGuard(
            new SemaphoreSlim(Pool, Pool)
        )
    )
)
{
    private const int Pool = 12;
}
