using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Entities;

namespace Apia.Memory.Branch;

/// <summary>Entities of the stores, with the staged changes applied.</summary>
// A scoped branch asks for the incomplete blob of any entity. A memory with blobs of that entity answers before this.
public sealed class AllStoredStagedEntities(IStores stores, IStagings stagings) : IAllEntities
{
    public IEntities<T> Entities<T>() =>
        IsIncompleteBlob(typeof(T))
            ? new EmptyEntities<T>()
            : stagings.Staging<T>()
                .Entities(stores.Store<T>());

    private static bool IsIncompleteBlob(Type entity) =>
        entity.IsGenericType && entity.GetGenericTypeDefinition() == typeof(IncompleteNewBlob<>);
}
