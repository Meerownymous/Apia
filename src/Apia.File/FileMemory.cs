using System.Collections.Concurrent;
using Apia;

namespace Apia.File;

/// <summary>File-backed IMemory. Stores records as JSON files on disk, one file per entity type.</summary>
public sealed class FileMemory(
    ConcurrentDictionary<Type, object> stores,
    ConcurrentDictionary<Type, object> aggregateSources,
    ConcurrentDictionary<Type, object> projectionSources)
    : IMemory
{
    public IAggregateSource<T> Aggregate<T>()
    {
        if (!aggregateSources.TryGetValue(typeof(T), out var src))
            throw new InvalidOperationException($"No store registered for {typeof(T).Name}.");
        return (IAggregateSource<T>)src;
    }

    public IProjectionSource<T> Projection<T>()
    {
        if (!projectionSources.TryGetValue(typeof(T), out var src))
            throw new InvalidOperationException($"No store registered for {typeof(T).Name}.");
        return (IProjectionSource<T>)src;
    }

    public IVault<T> Vault<T>()
    {
        if (!stores.TryGetValue(typeof(T), out var store))
            throw new InvalidOperationException($"No store registered for {typeof(T).Name}.");
        return new FileVault<T>((FileEntityStore<T>)store);
    }

    public IBranch Branch() => new FileBranch(stores, aggregateSources, projectionSources);
}
