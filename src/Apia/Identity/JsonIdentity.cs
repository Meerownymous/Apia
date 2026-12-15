using System.Text.Json;

namespace Apia.Identity;

/// <summary>An identity of an entity by the hash of its JSON, the same for every entity whose members hold equal values.</summary>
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
