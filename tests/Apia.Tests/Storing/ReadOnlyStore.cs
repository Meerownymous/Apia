using Apia.Memory.Store;
using OneOf;
using Replycate;

namespace Apia.Tests.Storing;

/// <summary>Store without entities that throws on every write.</summary>
public sealed class ReadOnlyStore<T>()
    : StoreEnvelope<T>(
        id =>
            Task.FromResult<OneOf<Versioned<T>, NoSuch<Guid>>>(new NoSuch<Guid>(id)),
        _ => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>()),
        AsyncEnumerable.Empty<T>,
        _ => AsyncEnumerable.Empty<T>(),
        (_, _, _) => throw new IOException($"The store of {typeof(T).Name} refuses every write.")
    );
