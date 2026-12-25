using Apia.Identity;
using Apia.Indexes;
using Apia.Kinds;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Stores in files under one directory, which all stage their writes in the given change set.</summary>
public sealed class FileStores(
    string directory,
    IIdentities identities,
    IIndexes indexes,
    IFileChangeSet changeSet,
    IGuard guard
)
    : IStores
{
    private readonly KeptKindValues stores = new();

    public IStore<T> Store<T>() =>
        stores.Value(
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
