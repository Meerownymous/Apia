using Apia.Memory.Blueprint;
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
/// Memories in Postgres, each in a schema and a pool of its own, committing as widely as that pool, their posts with
/// the features.
/// </summary>
public sealed class FreshPostgresMemories(
    string connection,
    int pool,
    IChangeStagingStores<IDocumentSession> changeStagingStores,
    Func<IDocumentStore, IDocumentStore> documentsAsRecallDocuments,
    IFeature[] commonPostFeatures
)
    : IFreshMemories
{
    private const int POOL_SIZE = 12;

    public FreshPostgresMemories(string connection, int pool = POOL_SIZE)
        : this(connection, pool, new EmptyChangeStagingStores<IDocumentSession>(), documents => documents, [])
    {
    }

    public FreshPostgresMemories(string connection, IChangeStagingStores<IDocumentSession> changeStagingStores)
        : this(connection, POOL_SIZE, changeStagingStores, documents => documents, [])
    {
    }

    public FreshPostgresMemories(string connection, Func<IDocumentStore, IDocumentStore> documentsAsRecallDocuments)
        : this(connection, POOL_SIZE, new EmptyChangeStagingStores<IDocumentSession>(), documentsAsRecallDocuments, [])
    {
    }

    public FreshPostgresMemories(string connection, IFeature[] commonPostFeatures)
        : this(connection, POOL_SIZE, new EmptyChangeStagingStores<IDocumentSession>(), documents => documents, commonPostFeatures)
    {
    }

    public IMemory Memory(IWarps warps) =>
        ExampleMemory(warps, changeStagingStores, documents => new PostgresContents(documents), commonPostFeatures);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            warps,
            changeStagingStores.With(_ => store),
            documents => new PostgresContents(documents),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        ExampleMemory(warps, changeStagingStores, _ => contents, commonPostFeatures);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) =>
        ExampleMemory(
            warps,
            changeStagingStores,
            documents => new PostgresContents(documents),
            PostFeatures(commonPostFeatures, postFeatures)
        );

    /// <summary>A memory of the example entities in a fresh schema, its posts with the features.</summary>
    private IMemory ExampleMemory(
        IWarps warps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        Func<IDocumentStore, IContents> documentsAsContents,
        IFeature[] postFeatures
    ) =>
        ExampleMemory(
            Documents(),
            warps,
            changeStagingStores,
            documentsAsContents,
            postFeatures
        );

    /// <summary>A memory of the example entities in the Marten store, its posts with the features.</summary>
    private IMemory ExampleMemory(
        IDocumentStore documents,
        IWarps warps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        Func<IDocumentStore, IContents> documentsAsContents,
        IFeature[] postFeatures
    ) =>
        new DeterminismVerifyingMemory(
            new PostgresMemory(
                documentsAsRecallDocuments(documents),
                documents,
                warps,
                new ProcessGuard(
                    new SemaphoreSlim(pool, pool)
                ),
                changeStagingStores,
                new ExampleBlueprint(
                    documentsAsContents(documents),
                    postFeatures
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

    /// <summary>The given post features, behind each common one of a kind they lack.</summary>
    private static IFeature[] PostFeatures(IFeature[] common, IFeature[] given) =>
        // A feature of one kind twice would imprint the store of posts twice, and raise its count twice.
        [
            .. common.Where(feature => given.All(each => each.GetType() != feature.GetType())),
            .. given
        ];
}
