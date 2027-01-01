using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Entities of which there are none.</summary>
public sealed class EmptyEntities<T>()
    : EntitiesEnvelope<T>(
        id => Task.FromResult<OneOf<T, NotFound>>(new NotFound(id)),
        AsyncEnumerable.Empty<T>,
        _ => AsyncEnumerable.Empty<T>()
    );
