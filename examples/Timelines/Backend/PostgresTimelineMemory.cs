using Apia.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using JasperFx;
using Marten;
using Npgsql;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.Backend;

/// <summary>The timelines and their photos kept in a Postgres schema, committing as widely as the connection pool carries.</summary>
public sealed class PostgresTimelineMemory(string connection, string schema) : MemoryEnvelope(() =>
    Composed(
        Documents(connection, schema)
    )
)
{
    private const int Pool = 12;

    /// <summary>The timelines over the document store, their photos beside them in its schema.</summary>
    private static IMemory Composed(IDocumentStore documents) =>
        new BlobMemory<Photo>(
            new PostgresContents(documents),
            new EmptyWarps(),
            new PostgresMemory(
                documents,
                new TimelineIdentities(),
                new EmptyWarps(),
                new ProcessGuard(
                    new SemaphoreSlim(Pool, Pool)
                )
            )
        );

    private static IDocumentStore Documents(string connection, string schema) =>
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
                .Identity(timeline => timeline.TimelineId)
                .Index(timeline => timeline.OwnerId);
            options.Schema.For<Post>()
                .Identity(post => post.PostId)
                .Index(post => post.OwnerId)
                .Index(post => post.TimelineId);
            options.Schema.For<Tag>()
                .Identity(tag => tag.TagId)
                .Index(tag => tag.OwnerId)
                .Index(tag => tag.PostId);
        });
}
