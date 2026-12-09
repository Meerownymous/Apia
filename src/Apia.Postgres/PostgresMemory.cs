using System.Collections.Concurrent;
using System.Reflection;
using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>
/// A memory keeping its entities in Postgres through a Marten store, for production and several instances over
/// one database.
/// </summary>
/// <remarks>
/// Composed from a connection string it brings its own settings; make one per process, since each has a
/// connection pool of its own. Composed from a document store, configure that store so that its id members agree
/// with the identities; the guard then sets how many commits run at once: as wide as the connection pool carries,
/// narrower where commits of one entity type race. Reads see committed state and run outside the guard. One
/// entity type takes a specialised store at composition, the seam that replaces it without touching a use case;
/// the memory keeps one transaction per commit, the session's, and every store writes through it. A blob's raw
/// data lies in <c>apia_contents</c> of the store's schema, written outside the commit's transaction and reached once
/// the commit goes through.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    /// <summary>The connections a memory's pool holds at most, where the connection string names no number.</summary>
    private const int Pool = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int Prepared = 32;


    /// <summary>
    /// A memory of the identified types in the database at the connection string, in Marten's default schema, which
    /// it creates and updates as Marten does, keeping no blobs.
    /// </summary>
    public PostgresMemory(string connection, params IIdentities[] identities)
        : this(connection, "public", identities)
    {
    }

    /// <summary>The memory of the connection string and the identities, keeping its tables in the given schema.</summary>
    public PostgresMemory(string connection, string schema, params IIdentities[] identities)
        : this(
            connection,
            schema,
            new JoinedIdentities(identities),
            new EmptyWarps()
        )
    {
    }

    /// <summary>The memory of the connection string in the given schema, with the warps for its queries.</summary>
    public PostgresMemory(string connection, string schema, IIdentities identities, IWarps warps)
        : base(() =>
            Composed(
                Settings(connection),
                schema,
                identities,
                warps,
                new ConcurrentDictionary<Type, MemberInfo>()
            )
        )
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it, keeping no blobs.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits
    )
        : this(store, identities, warps, new EmptyBlobs(), commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made in every session the memory opens and queueing its writes there, as Store, Delete and QueueSqlCommand do, so they go out with the commit.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    )
        : this(store, identities, warps, new EmptyBlobs(), commits, stores)
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it, keeping blobs of the given blob types.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IBlobs blobs, IGuard commits
    )
        : this(store, identities, warps, blobs, commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory keeping blobs of the given blob types, in which the given types keep a specialised store made in every session the memory opens.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    )
        : this(
            store,
            identities,
            warps,
            blobs,
            new PostgresContents(store),
            commits,
            stores
        )
    {
    }

    /// <summary>
    /// A memory keeping blobs of the given blob types with their raw data in the given contents, an object store as
    /// well, in which the given types keep a specialised store made in every session the memory opens.
    /// </summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    )
        : base(() =>
            Composed(
                store,
                identities,
                warps,
                blobs,
                contents,
                commits,
                stores
            )
        )
    {
    }

    /// <summary>The connection string with a bounded pool and prepared statements, wherever it names neither.</summary>
    private static NpgsqlConnectionStringBuilder Settings(string connection)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(Pool, settings.MinPoolSize);
        if (!settings.ShouldSerialize("Max Auto Prepare"))
            settings.MaxAutoPrepare = Prepared;
        return settings;
    }

    /// <summary>
    /// A Marten store over the schema, which keeps the documents of a type under the member noted for it by the time
    /// Marten first lays the type out.
    /// </summary>
    private static IDocumentStore Documents(string connection, string schema, IDictionary<Type, MemberInfo> members) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.Policies.ForAllDocuments(mapping =>
            {
                if (members.TryGetValue(mapping.DocumentType, out var member))
                    mapping.IdMember = member;
            });
        });

    /// <summary>
    /// The memory over a Marten store of its own in the schema, keeping no blobs, its commits as wide as the pool of
    /// the settings, each type's documents kept under the member noted for it.
    /// </summary>
    private static IMemory Composed(
        NpgsqlConnectionStringBuilder settings,
        string schema,
        IIdentities identities,
        IWarps warps,
        IDictionary<Type, MemberInfo> members
    ) =>
        Composed(
            Documents(settings.ConnectionString, schema, members),
            new MemberVerifyingIdentities(identities),
            warps,
            new EmptyBlobs(),
            new ProcessGuard(
                new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)
            ),
            new IdMemberNotingStores(
                identities,
                members,
                new EmptyStores<IDocumentSession>()
            )
        );

    /// <summary>The memory over the Marten store, its raw data in the store's contents, its commits passing the given guard.</summary>
    private static IMemory Composed(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    ) =>
        Composed(
            store,
            identities,
            warps,
            blobs,
            new PostgresContents(store),
            commits,
            stores
        );

    /// <summary>The memory over the Marten store, its commits passing the given guard.</summary>
    private static IMemory Composed(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IBlobs blobs,
        IContents contents,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores
    )
    {
        var identified = new BlobIdentities(blobs, identities);
        return new AsMemory(
            new AsRecall(
                new AllBlobEntities(
                    blobs,
                    contents,
                    new AllPostgresEntities(store, identified, stores)
                ),
                warps
            ),
            new PostgresBranches(store, identified, warps, blobs, contents, commits, stores)
        );
    }
}
