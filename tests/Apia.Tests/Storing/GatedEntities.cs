using Apia.Memory.Entities;

namespace Apia.Tests.Storing;

/// <summary>Entities that are given by id only once the gate opens.</summary>
public sealed class GatedEntities<T>(Task gate, IEntities<T> inner)
    : EntitiesEnvelope<T>(
        async id =>
        {
            await gate;
            return await inner.Entity(id);
        },
        inner.All,
        inner.Matching
    );
