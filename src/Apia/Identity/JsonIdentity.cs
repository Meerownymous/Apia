using System.Text.Json;

namespace Apia.Identity;

/// <summary>An identity by the hash of an entity's JSON, the same for entities with equal values.</summary>
/// <remarks>An entity that JSON refuses throws its exception.</remarks>
public sealed class JsonIdentity<TEntity>()
    : IdentityEnvelope<TEntity>(
        new AsIdentity<TEntity>(entity =>
            new BytesIdentity()
                .Of(
                    JsonSerializer.SerializeToUtf8Bytes(entity)
                )
        )
    );
