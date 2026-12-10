using System.Collections.Concurrent;
using System.Reflection;
using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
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
/// with the blueprints; the guard then sets how many commits run at once: as wide as the connection pool carries,
/// narrower where commits of one entity type race. Reads see committed state and run outside the guard. One
/// entity type takes a specialised store at composition, the seam that replaces it without touching a use case;
/// the memory keeps one transaction per commit, the session's, and every store writes through it. A
/// type whose blueprint names a <see cref="BlobFeature"/> keeps blobs, their raw data in <see cref="PostgresContents"/>
/// over the same document store or in any other contents.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    /// <summary>The connections a memory's pool holds at most, where the connection string names no number.</summary>
    private const int Pool = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int Prepared = 32;

    /// <summary>
    /// A memory of these types in the database at the connection string, in Marten's default schema, which it
    /// creates and updates as Marten does.
    /// </summary>
    public PostgresMemory(string connection, params IBlueprints[] types)
        : this(connection, "public", types)
    {
    }

    /// <summary>The memory of the connection string and the types, keeping its tables in the given schema.</summary>
    public PostgresMemory(string connection, string schema, params IBlueprints[] types)
        : this(connection, schema, new EmptyWarps(), types)
    {
    }

    /// <summary>The memory of the connection string in the given schema, with the warps for its queries.</summary>
    public PostgresMemory(string connection, string schema, IWarps warps, params IBlueprints[] types)
        : this(
            connection,
            schema,
            warps,
            new JoinedBlueprints(types)
        )
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it.</summary>
    public PostgresMemory(IDocumentStore store, IWarps warps, IGuard commits, params IBlueprints[] types)
        : this(store, warps, commits, new EmptyStores<IDocumentSession>(), types)
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made in every session the memory opens and queueing its writes there, as Store, Delete and QueueSqlCommand do, so they go out with the commit.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IWarps warps,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores,
        params IBlueprints[] types
    )
        : this(
            store,
            warps,
            commits,
            stores,
            new JoinedBlueprints(types)
        )
    {
    }

    private PostgresMemory(string connection, string schema, IWarps warps, IBlueprints types)
        : base(() =>
            types.Memory(
                warps,
                Plain(
                    Settings(connection),
                    schema,
                    types.Identities(),
                    warps,
                    new ConcurrentDictionary<Type, MemberInfo>()
                )
            )
        )
    {
    }

    private PostgresMemory(
        IDocumentStore store,
        IWarps warps,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> stores,
        IBlueprints types
    )
        : base(() =>
            types.Memory(
                warps,
                Plain(
                    store,
                    types.Identities(),
                    warps,
                    commits,
                    stores
                )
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
    /// The memory over a Marten store of its own in the schema, ahead of any feature, its commits as wide as the pool of
    /// the settings, each type's documents kept under the member noted for it.
    /// </summary>
    private static IMemory Plain(
        NpgsqlConnectionStringBuilder settings,
        string schema,
        IIdentities identities,
        IWarps warps,
        IDictionary<Type, MemberInfo> members
    ) =>
        Plain(
            Documents(settings.ConnectionString, schema, members),
            new MemberVerifyingIdentities(identities),
            warps,
            new ProcessGuard(
                new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)
            ),
            new IdMemberNotingStores(
                identities,
                members,
                new EmptyStores<IDocumentSession>()
            )
        );

    /// <summary>The memory over the Marten store ahead of any feature, its commits passing the given guard.</summary>
    private static IMemory Plain(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresPerCommit<IDocumentSession> specialised
    )
    {
        var stores = new SessionOpeningStores(store, identities, specialised);
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(stores),
                warps
            ),
            new StoreBranches(
                stores,
                identities,
                warps,
                new RetryingCommitStep(
                    stores,
                    new TurnTakingCommitStep(
                        commits,
                        new PostgresCommitStep(store, identities, specialised)
                    )
                )
            )
        );
    }
}
