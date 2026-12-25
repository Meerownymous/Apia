using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Marten;
using Marten.Schema;
using Npgsql;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>A memory in Postgres, which uses Marten to store its entities.</summary>
/// <remarks>
/// Throws InvalidOperationException if the document store uses another id member for an entity than its identity names.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    /// <summary>The most connections of the pool, if the connection string names no number.</summary>
    private const int DEFAULT_POOL_SIZE = 20;

    /// <summary>How many statements a connection keeps prepared, if the connection string names no number.</summary>
    private const int DEFAULT_PREPARED_STATEMENTS = 32;

    // The most letters that Marten adds to the alias of an entity: pkey_mt_doc_<alias>_id.
    private const int MARTEN_AFFIX_LETTERS = 15;
    private const int DIGEST_DIGITS = 8;
    // This much of an alias stays before its digest, so Postgres shortens neither the name of the table nor that of its
    // key.
    private const int KEPT_ALIAS_LETTERS =
        PostgresqlIdentifier.DefaultMaxLength - MARTEN_AFFIX_LETTERS - DIGEST_DIGITS - 1;

    /// <summary>A memory in the public schema of the database, which creates and updates its tables there.</summary>
    public PostgresMemory(string connection, params IBlueprint[] blueprints)
        : this(connection, "public", blueprints)
    {
    }

    /// <summary>A memory in a schema of the database.</summary>
    public PostgresMemory(string connection, string schema, params IBlueprint[] blueprints)
        : this(connection, schema, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory in a schema of the database that answers queries through the given warps.</summary>
    public PostgresMemory(string connection, string schema, IWarps warps, params IBlueprint[] blueprints)
        : this(connection, schema, _ => warps, blueprints)
    {
    }

    /// <summary>A memory in a schema of the database, whose warps are made from its Marten store.</summary>
    public PostgresMemory(
        string connection, string schema, Func<IDocumentStore, IWarps> documentsAsWarps, params IBlueprint[] blueprints
    )
        : this(connection, schema, documentsAsWarps, new EmptyChangeStagingStores<IDocumentSession>(), blueprints)
    {
    }

    /// <summary>
    /// A memory in a schema of the database, with change staging stores that use a session of Marten.
    /// </summary>
    public PostgresMemory(
        string connection,
        string schema,
        Func<IDocumentStore, IWarps> documentsAsWarps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : this(
            new Lazy<NpgsqlConnectionStringBuilder>(() => Settings(connection)),
            schema,
            documentsAsWarps,
            changeStagingStores,
            new ConcurrentDictionary<Type, MemberInfo>(),
            new ConcurrentDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>>(),
            new JoinedBlueprint(blueprints)
        )
    {
    }

    /// <summary>A memory in the given Marten store, with one table for each kind of entity.</summary>
    public PostgresMemory(IDocumentStore store, IWarps warps, IGuard commits, params IBlueprint[] blueprints)
        : this(store, store, warps, commits, blueprints)
    {
    }

    /// <summary>
    /// A memory that recalls from one Marten store, while its branches read and commit in another one.
    /// </summary>
    // So the recall can read a replica.
    public PostgresMemory(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IWarps warps,
        IGuard commits,
        params IBlueprint[] blueprints
    )
        : this(
            recallDocuments,
            memorizingDocuments,
            warps,
            commits,
            new EmptyChangeStagingStores<IDocumentSession>(),
            blueprints
        )
    {
    }

    /// <summary>A memory in the given Marten store, with change staging stores that use a session of Marten.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IWarps warps,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : this(store, store, warps, commits, changeStagingStores, blueprints)
    {
    }

    /// <summary>
    /// A memory with one Marten store for the recall, one for its branches, and change staging stores.
    /// </summary>
    public PostgresMemory(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IWarps warps,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : base(
            new ImprintedMemory(
                // A statement does not see what a branch has staged, so a branch counts what it reads.
                warps.With(
                    new PostgresCountWarp(
                        recallDocuments,
                        memorizingDocuments,
                        new IdMemberVerifyingIdentities(
                            recallDocuments,
                            new IdMemberVerifyingIdentities(
                                memorizingDocuments,
                                new JoinedBlueprint(blueprints)
                                    .Identities()
                            )
                        ),
                        changeStagingStores
                    )
                ),
                warps,
                // A branch writes raw data, so it goes to the primary like every other change.
                new PostgresContents(memorizingDocuments),
                (identities, _) =>
                    StoreMemory(
                        recallDocuments,
                        memorizingDocuments,
                        new RememberingIdentities(
                            new IdMemberVerifyingIdentities(
                                recallDocuments,
                                new IdMemberVerifyingIdentities(memorizingDocuments, identities)
                            )
                        ),
                        commits,
                        changeStagingStores,
                        new JoinedBlueprint(blueprints)
                    ),
                new JoinedBlueprint(blueprints)
            )
        )
    {
    }

    /// <summary>The memory of these settings, whose Marten store uses the noted id members.</summary>
    private PostgresMemory(
        Lazy<NpgsqlConnectionStringBuilder> settings,
        string schema,
        Func<IDocumentStore, IWarps> documentsAsWarps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IDictionary<Type, MemberInfo> idMembers,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IBlueprint blueprint
    )
        : this(
            settings,
            new Lazy<IDocumentStore>(() =>
                Documents(
                    Unreset(settings.Value),
                    schema,
                    idMembers,
                    indexMembers
                )
            ),
            // A warp runs its own statements, so its connections are reset as the connection string says.
            new Lazy<IWarps>(() =>
                documentsAsWarps(
                    Documents(settings.Value.ConnectionString, schema, idMembers, indexMembers)
                )
            ),
            changeStagingStores,
            idMembers,
            indexMembers,
            blueprint
        )
    {
    }

    /// <summary>
    /// The memory in this Marten store, which runs as many commits at once as its pool has connections.
    /// </summary>
    private PostgresMemory(
        Lazy<NpgsqlConnectionStringBuilder> settings,
        Lazy<IDocumentStore> documents,
        Lazy<IWarps> warps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IDictionary<Type, MemberInfo> idMembers,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IBlueprint blueprint
    )
        : base(
            new ImprintedMemory(
                // A statement does not see what a branch has staged, so a branch counts what it reads.
                new MemberNotingWarps(
                    blueprint,
                    idMembers,
                    indexMembers,
                    new Lazy<IWarps>(() =>
                        warps.Value.With(
                            new PostgresCountWarp(
                                documents.Value,
                                documents.Value,
                                new MemberVerifyingIdentities(
                                    blueprint.Identities()
                                ),
                                changeStagingStores
                            )
                        )
                    )
                ),
                new MemberNotingWarps(blueprint, idMembers, indexMembers, warps),
                new PostgresContents(documents),
                (identities, indexes) =>
                    StoreMemory(
                        documents.Value,
                        settings.Value,
                        identities,
                        indexes,
                        idMembers,
                        indexMembers,
                        changeStagingStores,
                        blueprint
                    ),
                blueprint
            )
        )
    {
    }

    /// <summary>The connection string, set to reuse connections without a reset unless it says otherwise.</summary>
    private static string Unreset(NpgsqlConnectionStringBuilder settings)
    {
        var unreset = new NpgsqlConnectionStringBuilder(settings.ConnectionString);
        // Apia changes no settings of a connection, and a commit resets one that an added store has used.
        if (!unreset.ShouldSerialize("No Reset On Close"))
            unreset.NoResetOnClose = true;
        return unreset.ConnectionString;
    }

    /// <summary>
    /// The connection string with a default pool size and prepared statements, unless it names its own.
    /// </summary>
    private static NpgsqlConnectionStringBuilder Settings(string connection)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(DEFAULT_POOL_SIZE, settings.MinPoolSize);
        if (!settings.ShouldSerialize("Max Auto Prepare"))
            settings.MaxAutoPrepare = DEFAULT_PREPARED_STATEMENTS;
        return settings;
    }

    /// <summary>A Marten store in this schema, which uses the noted id members and indexes.</summary>
    private static IDocumentStore Documents(
        string connection,
        string schema,
        IDictionary<Type, MemberInfo> members,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers
    ) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.Policies.ForAllDocuments(mapping =>
            {
                // Marten makes the names of the indexes from that of the table, so the table gets its name first.
                mapping.Alias = DigestSuffixed(mapping.Alias, $"{mapping.DocumentType}");
                if (members.TryGetValue(mapping.DocumentType, out var member))
                    mapping.IdMember = member;
                if (indexMembers.TryGetValue(mapping.DocumentType, out var indexes))
                {
                    // The columns come first, for an index names the column of each member that has one.
                    AddColumns(mapping, indexes);
                    AddIndexes(mapping, indexes);
                }
            });
        });

    /// <summary>The alias, shortened if it is long, with a digest of the full name at its end.</summary>
    private static string DigestSuffixed(string alias, string fullName) =>
        string.Concat(
            alias.AsSpan(
                0,
                Math.Min(alias.Length, KEPT_ALIAS_LETTERS)
            ),
            "_",
            Convert.ToHexStringLower(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(fullName)
                )
            ).AsSpan(0, DIGEST_DIGITS)
        );

    /// <summary>Gives each indexed member a column of its own, if a column can keep its exact value.</summary>
    private static void AddColumns(DocumentMapping mapping, IReadOnlyCollection<IReadOnlyList<MemberInfo>> indexes)
    {
        foreach (var member in
            indexes.SelectMany(index => index)
                .DistinctBy(member => member.Name)
                .Where(member => member.Name != mapping.IdMember?.Name)
                .Where(member =>
                    new IsKeptInColumn(member)
                        .Holds()
                )
        )
        {
            var column = mapping.DuplicateField([member]);
            // The name of a member may be a reserved word of Postgres, or a column that Marten already has.
            column.ColumnName = $"member_{column.ColumnName}";
        }
    }

    /// <summary>Adds each index to the table of the entity.</summary>
    private static void AddIndexes(DocumentMapping mapping, IReadOnlyCollection<IReadOnlyList<MemberInfo>> indexes)
    {
        foreach (var index in indexes)
        {
            var computedIndex = new ComputedIndex(
                mapping,
                index.Select(each => new[] { each })
                    .ToArray()
            );
            // Marten throws if a name is too long for Postgres.
            computedIndex.Name = PostgresqlIdentifier.Shorten(computedIndex.Name);
            mapping.Indexes.Add(computedIndex);
        }
    }

    /// <summary>The memory made of the stores in this Marten store.</summary>
    // It runs as many commits at once as its pool has connections.
    private static IMemory StoreMemory(
        IDocumentStore documents,
        NpgsqlConnectionStringBuilder settings,
        IIdentities identities,
        IIndexes indexes,
        IDictionary<Type, MemberInfo> members,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint
    ) =>
        StoreMemory(
            documents,
            documents,
            new MemberVerifyingIdentities(identities),
            new ProcessGuard(
                new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)
            ),
            new MemberNotingStagingStores(
                identities,
                members,
                new IndexNotingStagingStores(
                    indexes,
                    indexMembers,
                    changeStagingStores
                )
            ),
            blueprint
        );

    /// <summary>
    /// The memory that recalls from one Marten store, while its branches read and commit in another one.
    /// </summary>
    private static IMemory StoreMemory(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint
    )
    {
        // The decisions of a branch depend on what it reads, so it reads in the same store that it commits to. A stale
        // commit checks its reads there again.
        var stores = ReadOnlyStores(memorizingDocuments, memorizingDocuments, identities, changeStagingStores);
        var countTable = new PostgresCountTable(memorizingDocuments);
        var recallCountTable = new PostgresCountTable(recallDocuments);
        // A read writes nothing, so its counts are never raised.
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(
                    new ImprintedStores(
                        blueprint,
                        // A replica cannot create a table, so the primary creates it, and replication copies it over.
                        ReadOnlyStores(recallDocuments, memorizingDocuments, identities, changeStagingStores),
                        new PostgresCountedReads(
                            recallDocuments,
                            session => SessionStores(session, memorizingDocuments, identities, changeStagingStores),
                            recallCountTable
                        ),
                        new PostgresCommitCounts(
                            recallDocuments.LightweightSession(),
                            recallCountTable
                        )
                    )
                )
            ),
            new StoreMemorizing(
                new ImprintedStores(
                    blueprint,
                    stores,
                    new PostgresCountedReads(
                        memorizingDocuments,
                        session => SessionStores(session, memorizingDocuments, identities, changeStagingStores),
                        countTable
                    ),
                    new PostgresCommitCounts(
                        memorizingDocuments.LightweightSession(),
                        countTable
                    )
                ),
                identities,
                new RetryingCommit(
                    stores,
                    new TurnTakingCommit(
                        commits,
                        new BundlingCommit(
                            memorizingDocuments,
                            changeStagingStores,
                            new CountTableCreatingCommit(
                                countTable,
                                new PostgresCommit(
                                    memorizingDocuments,
                                    identities,
                                    changeStagingStores,
                                    blueprint,
                                    countTable
                                )
                            )
                        )
                    )
                )
            )
        );
    }

    /// <summary>The stores that read one Marten store and throw at every write.</summary>
    // Missing tables are created through the store of the branches.
    private static IStores ReadOnlyStores(
        IDocumentStore documents,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new IdentityVerifyingStores(
            identities,
            new TableCreatingStores(
                memorizingDocuments,
                new WriteForbiddingPostgresStores(
                    documents.LightweightSession(),
                    identities,
                    changeStagingStores
                )
            )
        );

    /// <summary>The stores that read through this session, once their missing tables are created.</summary>
    private static IStores SessionStores(
        IDocumentSession session,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new IdentityVerifyingStores(
            identities,
            new TableCreatingStores(
                memorizingDocuments,
                new PostgresStores(session, identities, changeStagingStores)
            )
        );

    /// <summary>The given stores, which create missing tables before every read.</summary>
    private sealed class TableCreatingStores(IDocumentStore documents, IStores inner) : IStores
    {
        public IStore<T> Store<T>() =>
            new TableCreatingStore<T>(
                documents,
                inner.Store<T>()
            );

        /// <summary>The given store, which creates missing tables before every read.</summary>
        private sealed class TableCreatingStore<T>(IDocumentStore documents, IStore<T> inner)
            : StoreEnvelope<T>(
                id =>
                    TablesCreated(documents, inner)
                        .Then(() => inner.Entity(id)),
                ids =>
                    TablesCreated(documents, inner)
                        .Then(() => inner.Versions(ids)),
                () =>
                    AfterTablesCreated(documents, inner, store => store.All()),
                conditions =>
                    AfterTablesCreated(documents, inner, store => store.Matching(conditions)),
                inner.Write
            )
        {
            /// <summary>The given store, once the missing tables are created.</summary>
            private static async Task<IStore<T>> TablesCreated(IDocumentStore documents, IStore<T> inner)
            {
                // The first read creates the tables of all mapped entities. An entity that is mapped only on its first
                // use gets its id member then, so its own read creates its table.
                foreach (var mapped in documents.Options.AllKnownDocumentTypes())
                    await documents.Storage.Database.EnsureStorageExistsAsync(mapped.DocumentType);
                return inner;
            }

            /// <summary>The entities of this read, once the missing tables are created.</summary>
            private static async IAsyncEnumerable<T> AfterTablesCreated(
                IDocumentStore documents,
                IStore<T> inner,
                Func<IStore<T>, IAsyncEnumerable<T>> storeAsEntities
            )
            {
                await foreach (
                    var entity in
                        storeAsEntities(
                            await TablesCreated(documents, inner)
                        )
                )
                    yield return entity;
            }
        }
    }
}
