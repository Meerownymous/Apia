using Apia.Identity;
using Apia.Indexes;
using Apia.Sources;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Stores that keep entities in files under one directory and stage their writes in a change set.</summary>
public sealed class FileStores(
    string directory,
    IIdentities identities,
    IIndexes indexes,
    IFileChangeSet changeSet,
    IGuard guard
)
    : IStores
{
    private readonly StickyObjectSource stores = new();

    public IStore<T> Store<T>() =>
        stores.Object(
            (directory, identities, indexes, changeSet, guard),
            static parts =>
                new FileStore<T>(
                    new IdVerifyingIdentity<T>(parts.identities),
                    parts.indexes.Of<T>(),
                    parts.changeSet,
                    parts.guard,
                    new IndexedEntityFiles<T>(parts.directory, new SystemTextEntityJson<T>())
                )
        );
}
