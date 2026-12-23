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

/// <summary>A memory in Postgres, kept through a Marten store.</summary>
/// <remarks>
/// A document store that keeps an entity under another member than its identity names throws InvalidOperationException.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    /// <summary>The connections of the pool at most, where the connection string names no number.</summary>
    private const int DEFAULT_POOL_SIZE = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int DEFAULT_PREPARED_STATEMENTS = 32;

    // The most that Marten puts around the alias of an entity: pkey_mt_doc_<alias>_id.
    private const int MARTEN_AFFIX_LETTERS = 15;
    private const int DIGEST_DIGITS = 8;
    // What an alias keeps ahead of its digest, so that Postgres cuts neither the table nor its key.
    private const int KEPT_ALIAS_LETTERS =
        PostgresqlIdentifier.DefaultMaxLength - MARTEN_AFFIX_LETTERS - DIGEST_DIGITS - 1;

    /// <summary>
    /// A memory in the database at the connection string, in the public schema, which it creates and updates.
    /// </summary>
    public PostgresMemory(string connection, params IBlueprint[] blueprints)
        : this(connection, "public", blueprints)
    {
    }

    /// <summary>A memory in the given schema of the database at the connection string.</summary>
    public PostgresMemory(string connection, string schema, params IBlueprint[] blueprints)
        : this(connection, schema, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>A memory in the given schema that answers queries through the warps.</summary>
    public PostgresMemory(string connection, string schema, IWarps warps, params IBlueprint[] blueprints)
        : this(connection, schema, _ => warps, blueprints)
    {
    }

    /// <summary>A memory in the given schema that answers queries through warps made of its Marten store.</summary>
    public PostgresMemory(
        string connection, string schema, Func<IDocumentStore, IWarps> documentsAsWarps, params IBlueprint[] blueprints
    )
        : this(connection, schema, documentsAsWarps, new EmptyChangeStagingStores<IDocumentSession>(), blueprints)
    {
    }

    /// <summary>
    /// A memory in the given schema, with change staging stores that keep their entities through a Marten session.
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

    /// <summary>A memory over the Marten store, each entity in a document table of its own.</summary>
    public PostgresMemory(IDocumentStore store, IWarps warps, IGuard commits, params IBlueprint[] blueprints)
        : this(store, store, warps, commits, blueprints)
    {
    }

    /// <summary>A memory whose recall reads one Marten store, and whose branches read and commit through another.</summary>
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

    /// <summary>
    /// A memory over the Marten store, with change staging stores that keep their entities through a Marten session.
    /// </summary>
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
    /// A memory whose recall reads one Marten store, whose branches read and commit through another, and whose change
    /// staging stores keep entities in a session.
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
                // A statement sees no change that a branch has staged, so a branch counts what it reads.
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
                // A branch writes raw data, so it lies on the primary, as every change does.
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

    /// <summary>
    /// The memory of the settings in the given schema, whose Marten store keeps documents under the noted id members.
    /// </summary>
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
            // A warp runs statements of its own, so its connections are reset as the connection string says.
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
    /// The memory in the given Marten store, its commits as wide as the pool of the settings.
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
                // A statement sees no change that a branch has staged, so a branch counts what it reads.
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
                new PostgresContents(
                    () => documents.Value.Storage.Database.CreateConnection(),
                    () => documents.Value.Options.DatabaseSchemaName
                ),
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

    /// <summary>The connection string with connections reused unreset, wherever it names no reset.</summary>
    private static string Unreset(NpgsqlConnectionStringBuilder settings)
    {
        var unreset = new NpgsqlConnectionStringBuilder(settings.ConnectionString);
        // Apia leaves nothing behind on a connection, and a commit resets one that an added store took part in.
        if (!unreset.ShouldSerialize("No Reset On Close"))
            unreset.NoResetOnClose = true;
        return unreset.ConnectionString;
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
    /// A Marten store over the schema, which keeps documents under the noted id members and indexes the noted index
    /// members.
    /// </summary>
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
                // The indexes take their names from the table, so the table is named ahead of them.
                mapping.Alias = DigestSuffixed(mapping.Alias, $"{mapping.DocumentType}");
                if (members.TryGetValue(mapping.DocumentType, out var member))
                    mapping.IdMember = member;
                if (indexMembers.TryGetValue(mapping.DocumentType, out var indexes))
                {
                    // Columns first, for an index names the column of each member that has one.
                    AddColumns(mapping, indexes);
                    AddIndexes(mapping, indexes);
                }
            });
        });

    /// <summary>The alias, cut where it is long, with a digest of the full name behind it.</summary>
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

    /// <summary>Gives each indexed member a column of its own, wherever one holds it.</summary>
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
            // A member may bear a word that Postgres reserves, or the name of a column that Marten keeps.
            column.ColumnName = $"member_{column.ColumnName}";
        }
    }

    /// <summary>Adds each index to the table of the mapping.</summary>
    private static void AddIndexes(DocumentMapping mapping, IReadOnlyCollection<IReadOnlyList<MemberInfo>> indexes)
    {
        foreach (var index in indexes)
        {
            var computedIndex = new ComputedIndex(
                mapping,
                index.Select(each => new[] { each })
                    .ToArray()
            );
            // Marten throws at a name that Postgres would cut.
            computedIndex.Name = PostgresqlIdentifier.Shorten(computedIndex.Name);
            mapping.Indexes.Add(computedIndex);
        }
    }

    /// <summary>
    /// The memory of the stores in the Marten store, its commits as wide as the pool of the settings.
    /// </summary>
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
    /// The memory whose recall reads one Marten store, and whose branches read and commit through another as the guard
    /// admits.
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
        // A decision rests on what the branch reads, so the branch reads where it commits, and a stale commit asks its
        // reads again there.
        var stores = ReadOnlyStores(memorizingDocuments, memorizingDocuments, identities, changeStagingStores);
        var countTable = new PostgresCountTable(memorizingDocuments);
        var recallCountTable = new PostgresCountTable(recallDocuments);
        // A read writes nothing, so the counts its stores get are never raised.
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(
                    new ImprintedStores(
                        blueprint,
                        // A replica takes no table, so the primary creates each missing one, and replication carries it
                        // over.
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

    /// <summary>
    /// The stores that read one Marten store and throw at every write, each missing table created through the store of
    /// the branches.
    /// </summary>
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

    /// <summary>The stores that read Marten's tables through the session, each missing table created ahead.</summary>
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

    /// <summary>The given stores, which create each missing table the Marten store maps ahead of every read.</summary>
    private sealed class TableCreatingStores(IDocumentStore documents, IStores inner) : IStores
    {
        public IStore<T> Store<T>() =>
            new TableCreatingStore<T>(
                documents,
                inner.Store<T>()
            );

        /// <summary>The given store, which creates each missing table the Marten store maps ahead of every read.</summary>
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
            /// <summary>The given store, once each missing table the Marten store maps stands.</summary>
            private static async Task<IStore<T>> TablesCreated(IDocumentStore documents, IStore<T> inner)
            {
                // Every mapped table stands after the first read, so the first read of another entity creates none. An
                // entity the store maps on first use takes its id member there, so its own read creates its table.
                foreach (var mapped in documents.Options.AllKnownDocumentTypes())
                    await documents.Storage.Database.EnsureStorageExistsAsync(mapped.DocumentType);
                return inner;
            }

            /// <summary>The entities the given read yields, once each missing table the Marten store maps stands.</summary>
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
