using System.Text.Json;

namespace Apia.Identity;

/// <summary>Identity that gives equal values the same id.</summary>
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
