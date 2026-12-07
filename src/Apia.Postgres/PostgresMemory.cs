using Apia;
using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Memory.Vault;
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
public sealed class PostgresMemory : IMemory
{
    /// <summary>The connections a memory's pool holds at most, where the connection string names no number.</summary>
    private const int Pool = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int Prepared = 32;

    private readonly IRecall recall;
    private readonly IBranches branches;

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
        : this(Settings(connection), schema, new JoinedIdentities(identities))
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it, keeping no blobs.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits)
        : this(store, identities, warps, new EmptyBlobs(), commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made in every session the memory opens and queueing its writes there, as Store, Delete and QueueSqlCommand do, so they go out with the commit.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresIn<IDocumentSession> stores)
        : this(store, identities, warps, new EmptyBlobs(), commits, stores)
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it, keeping blobs of the given blob types.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IBlobs blobs, IGuard commits)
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
        IStoresIn<IDocumentSession> stores)
    {
        var contents = new PostgresContents(store);
        var identified = new BlobIdentities(blobs, identities);
        recall = new ComposedRecall(
            new BlobVaults(blobs, contents, new PostgresVaults(store, identified, stores)),
            warps);
        branches = new PostgresBranches(
            store,
            identified,
            warps,
            blobs,
            contents,
            commits,
            stores);
    }

    private PostgresMemory(NpgsqlConnectionStringBuilder settings, string schema, IIdentities identities)
        : this(
            Documents(settings.ConnectionString, schema, identities),
            new IdentitiesByMember(identities),
            new EmptyWarps(),
            new ProcessGuard(new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)))
    {
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;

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

    /// <summary>A Marten store keeping each identified type's id in the member its identity names.</summary>
    private static IDocumentStore Documents(string connection, string schema, IIdentities identities)
        => DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            identities.NoteIdMembers(new MartenDocumentIds(options));
        });
}
