using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Npgsql;

namespace Apia.Tests.Backend;

/// <summary>
/// Memories in Postgres at the given connection, each in a schema and a small pool of its own, committing as widely
/// as that pool, with the given specialised stores.
/// </summary>
public sealed class FreshPostgresMemories(string connection, int pool, ITargetedStores<IDocumentSession> stores)
    : IFreshMemories
{
    private const int POOL_SIZE = 12;

    public FreshPostgresMemories(string connection, int pool = POOL_SIZE)
        : this(connection, pool, new EmptyTargetedStores<IDocumentSession>())
    {
    }

    public FreshPostgresMemories(string connection, ITargetedStores<IDocumentSession> stores)
        : this(connection, POOL_SIZE, stores)
    {
    }

    public IMemory Memory(IWarps warps) => Composed(warps, stores, documents => new PostgresContents(documents));

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            stores.With(_ => store),
            documents => new PostgresContents(documents)
        );

    public IMemory Memory(IWarps warps, IContents contents) => Composed(warps, stores, _ => contents);

    private IMemory Composed(
        IWarps warps,
        ITargetedStores<IDocumentSession> specialisedStores,
        Func<IDocumentStore, IContents> documentsAsContents
    ) =>
        Composed(
            Documents(),
            warps,
            specialisedStores,
            documentsAsContents
        );

    private IMemory Composed(
        IDocumentStore documents,
        IWarps warps,
        ITargetedStores<IDocumentSession> specialisedStores,
        Func<IDocumentStore, IContents> documentsAsContents
    ) =>
        new PostgresMemory(
            documents,
            warps,
            new ProcessGuard(
                new SemaphoreSlim(pool, pool)
            ),
            specialisedStores,
            new ExampleBlueprint(
                documentsAsContents(documents)
            )
        );

    private IDocumentStore Documents() =>
        DocumentStore.For(options =>
        {
            options.Connection(
                Pooled(connection, pool)
            );
            options.AutoCreateSchemaObjects = AutoCreate.All;
            options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
            options.Schema.For<User>()
                .Identity(user => user.UserId);
            options.Schema.For<Post>()
                .Identity(post => post.PostId);
            options.Schema.For<Comment>()
                .Identity(comment => comment.CommentId);
            options.Schema.For<Measurement>()
                .Identity(measurement => measurement.MeasurementId);
            options.Schema.For<Note>()
                .Identity(note => note.NoteId);
            options.Schema.For<Concert>()
                .Identity(concert => concert.ConcertId);
        });

    private static string Pooled(string connection, int pool) =>
        new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = pool,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
