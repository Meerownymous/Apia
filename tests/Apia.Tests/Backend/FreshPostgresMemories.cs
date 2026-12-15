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
/// as that pool, with the given added stores.
/// </summary>
public sealed class FreshPostgresMemories(string connection, int pool, IChangeStagingStores<IDocumentSession> changeStagingStores)
    : IFreshMemories
{
    private const int POOL_SIZE = 12;

    public FreshPostgresMemories(string connection, int pool = POOL_SIZE)
        : this(connection, pool, new EmptyChangeStagingStores<IDocumentSession>())
    {
    }

    public FreshPostgresMemories(string connection, IChangeStagingStores<IDocumentSession> changeStagingStores)
        : this(connection, POOL_SIZE, changeStagingStores)
    {
    }

    public IMemory Memory(IWarps warps) => Composed(warps, changeStagingStores, documents => new PostgresContents(documents));

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            changeStagingStores.With(_ => store),
            documents => new PostgresContents(documents)
        );

    public IMemory Memory(IWarps warps, IContents contents) => Composed(warps, changeStagingStores, _ => contents);

    private IMemory Composed(
        IWarps warps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        Func<IDocumentStore, IContents> documentsAsContents
    ) =>
        Composed(
            Documents(),
            warps,
            changeStagingStores,
            documentsAsContents
        );

    private IMemory Composed(
        IDocumentStore documents,
        IWarps warps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        Func<IDocumentStore, IContents> documentsAsContents
    ) =>
        new DeterminismVerifyingMemory(
            new PostgresMemory(
                documents,
                warps,
                new ProcessGuard(
                    new SemaphoreSlim(pool, pool)
                ),
                changeStagingStores,
                new ExampleBlueprint(
                    documentsAsContents(documents)
                )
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
            options.Schema.For<Album>()
                .Identity(album => album.AlbumId);
            options.Schema.For<Poster>()
                .Identity(poster => poster.PosterId);
            options.Schema.For<Scan>()
                .Identity(scan => scan.ScanId);
            options.Schema.For<Recording>()
                .Identity(recording => recording.RecordingId);
        });

    private static string Pooled(string connection, int pool) =>
        new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = pool,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
