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

    public IStore<T> Store<T>() => stores.Value(this, static fileStores => fileStores.FileStore<T>());

    /// <summary>The store of one entity in its files.</summary>
    private IStore<T> FileStore<T>() =>
        new FileStore<T>(
            new IdVerifyingIdentity<T>(identities),
            indexes.Of<T>(),
            changeSet,
            guard,
            new IndexedEntityFiles<T>(directory, new SystemTextEntityJson<T>())
        );
}
