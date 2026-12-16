using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.Storing;

/// <summary>A store that holds nothing and throws on every write.</summary>
public sealed class WriteRefusingStore<T>()
    : StoreEnvelope<T>(
        id =>
            Task.FromResult<OneOf<Versioned<T>, NotFound>>(
                new NotFound(id)
            ),
        _ => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>()),
        AsyncEnumerable.Empty<T>,
        _ => AsyncEnumerable.Empty<T>(),
        (_, _, _) => throw new IOException($"The store of {typeof(T).Name} refuses every write.")
    );
