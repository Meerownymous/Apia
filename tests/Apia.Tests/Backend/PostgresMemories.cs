using Apia.Blobs;
using Apia.Composition;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Blobs;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Npgsql;

namespace Apia.Tests.Backend;

/// <summary>
/// The Postgres backend at the given connection, each memory in a schema and a small pool of its own, committing
/// as widely as that pool, its types kept by the given specialised stores where they name one.
/// </summary>
public sealed class PostgresMemories(string connection, int pool, IStoresPerCommit<IDocumentSession> stores)
    : ITheoryMemories
{
    private const int Pool = 12;

    public PostgresMemories(string connection, int pool = Pool)
        : this(connection, pool, new EmptyStores<IDocumentSession>())
    {
    }

    public PostgresMemories(string connection, IStoresPerCommit<IDocumentSession> stores)
        : this(connection, Pool, stores)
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
        IStoresPerCommit<IDocumentSession> specialised,
        Func<IDocumentStore, IContents> contents
    ) =>
        Composed(
            Documents(),
            warps,
            specialised,
            contents
        );

    private IMemory Composed(
        IDocumentStore documents,
        IWarps warps,
        IStoresPerCommit<IDocumentSession> specialised,
        Func<IDocumentStore, IContents> contents
    ) =>
        new ExampleBlobMemory(
            contents(documents),
            warps,
            new PostgresMemory(
                documents,
                new ExampleIdentities(),
                warps,
                new ProcessGuard(
                    new SemaphoreSlim(pool, pool)
                ),
                specialised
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
