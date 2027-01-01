using OneOf;
using Replycate;

namespace Apia.Memory.Entities;

/// <summary>Entities of which there are none.</summary>
public sealed class EmptyEntities<T>()
    : EntitiesEnvelope<T>(
        id => Task.FromResult<OneOf<T, NoSuch<Guid>>>(new NoSuch<Guid>(id)),
        AsyncEnumerable.Empty<T>,
        _ => AsyncEnumerable.Empty<T>()
    );
