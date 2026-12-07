using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using JasperFx;
using Marten;
using Npgsql;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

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
        new ProcessGuard(
            new SemaphoreSlim(Pool, Pool)
        )
    )
)
{
    private const int Pool = 12;
}
