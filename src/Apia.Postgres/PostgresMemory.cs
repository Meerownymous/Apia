using System.Collections.Concurrent;
using System.Reflection;
using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>A memory in Postgres, kept through a Marten store.</summary>
/// <remarks>
/// Composed from a connection string it brings its own settings and a connection pool of its own. Composed from a
/// document store it keeps that store's settings, whose id members agree with the blueprints, and the guard sets how
/// many commits run at once. Reads see committed state and run outside the guard. A commit is one transaction. Entities
/// the change staging stores hold are kept there. A blueprint naming a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    /// <summary>The connections of the pool at most, where the connection string names no number.</summary>
    private const int DEFAULT_POOL_SIZE = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int DEFAULT_PREPARED_STATEMENTS = 32;

    /// <summary>
    /// A memory of the blueprint in the database at the connection string, in Marten's default schema, which it
    /// creates and updates as Marten does.
    /// </summary>
    public PostgresMemory(string connection, params IBlueprint[] blueprints)
        : this(connection, "public", blueprints)
    {
    }

    /// <summary>The memory of the connection string and the blueprint, keeping its tables in the given schema.</summary>
    public PostgresMemory(string connection, string schema, params IBlueprint[] blueprints)
        : this(connection, schema, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>The memory of the connection string in the given schema, with the warps for its queries.</summary>
    public PostgresMemory(string connection, string schema, IWarps warps, params IBlueprint[] blueprints)
        : this(connection, schema, warps, [], blueprints)
    {
    }

    /// <summary>
    /// The memory of the connection string in the given schema, whose document tables follow the policies, such as a
    /// <see cref="MemberIndexingPolicy{T}"/>.
    /// </summary>
    public PostgresMemory(
        string connection,
        string schema,
        IWarps warps,
        IReadOnlyCollection<IDocumentPolicy> policies,
        params IBlueprint[] blueprints
    )
        : base(
            new ImprintedMemory(
                warps,
                identities =>
                    StoreMemory(
                        Settings(connection),
                        schema,
                        identities,
                        policies,
                        new ConcurrentDictionary<Type, MemberInfo>()
                    ),
                blueprints
            )
        )
    {
    }

    /// <summary>A memory over the Marten store, each entity in a document table of its own.</summary>
    public PostgresMemory(IDocumentStore store, IWarps warps, IGuard commits, params IBlueprint[] blueprints)
        : this(store, warps, commits, new EmptyChangeStagingStores<IDocumentSession>(), blueprints)
    {
    }

    /// <summary>
    /// A memory over the Marten store, in which the given change staging stores keep their entities, each made for a
    /// session, the change set of its writes, queued there as Store, Delete and QueueSqlCommand do.
    /// </summary>
    public PostgresMemory(
        IDocumentStore store,
        IWarps warps,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : base(
            new ImprintedMemory(
                warps,
                identities => StoreMemory(store, identities, commits, changeStagingStores),
                blueprints
            )
        )
    {
    }

    /// <summary>The connection string with a bounded pool and prepared statements, wherever it names neither.</summary>
    private static NpgsqlConnectionStringBuilder Settings(string connection)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(DEFAULT_POOL_SIZE, settings.MinPoolSize);
        if (!settings.ShouldSerialize("Max Auto Prepare"))
            settings.MaxAutoPrepare = DEFAULT_PREPARED_STATEMENTS;
        return settings;
    }

    /// <summary>
    /// A Marten store over the schema, which keeps its documents under the members noted for them and by the policies.
    /// </summary>
    private static IDocumentStore Documents(
        string connection,
        string schema,
        IReadOnlyCollection<IDocumentPolicy> policies,
        IDictionary<Type, MemberInfo> members
    ) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.Policies.ForAllDocuments(mapping =>
            {
                if (members.TryGetValue(mapping.DocumentType, out var member))
                    mapping.IdMember = member;
            });
            foreach (var policy in policies)
                options.Policies.OnDocuments(policy);
        });

    /// <summary>
    /// The memory of the stores in a Marten store of its own in the schema, its commits as wide as the pool of the
    /// settings, its documents kept under the members noted for them and by the policies.
    /// </summary>
    private static IMemory StoreMemory(
        NpgsqlConnectionStringBuilder settings,
        string schema,
        IIdentities identities,
        IReadOnlyCollection<IDocumentPolicy> policies,
        IDictionary<Type, MemberInfo> members
    ) =>
        StoreMemory(
            Documents(settings.ConnectionString, schema, policies, members),
            new MemberVerifyingIdentities(identities),
            new ProcessGuard(
                new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)
            ),
            new IdMemberNotingChangeStagingStores(
                identities,
                members,
                new EmptyChangeStagingStores<IDocumentSession>()
            )
        );

    /// <summary>The memory of the stores in the Marten store, its commits passing the given guard.</summary>
    private static IMemory StoreMemory(
        IDocumentStore store,
        IIdentities identities,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    )
    {
        var stores = new IdentityVerifyingStores(
            identities,
            new SessionOpeningStores(store, identities, changeStagingStores)
        );
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(stores)
            ),
            new StoreBranches(
                stores,
                identities,
                new RetryingCommit(
                    stores,
                    new TurnTakingCommit(
                        commits,
                        new PostgresCommit(store, identities, changeStagingStores)
                    )
                )
            )
        );
    }
}
