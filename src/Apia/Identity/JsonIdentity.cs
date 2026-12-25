using System.Text.Json;

namespace Apia.Identity;

/// <summary>An identity that hashes an entity's JSON, so entities with equal values have the same id.</summary>
/// <remarks>An entity that cannot be written as JSON throws the exception of the serializer.</remarks>
public sealed class JsonIdentity<TEntity>()
    : IdentityEnvelope<TEntity>(
        new AsIdentity<TEntity>(entity =>
            new BytesIdentity()
                .Of(
                    JsonSerializer.SerializeToUtf8Bytes(entity)
                )
        )
    );
