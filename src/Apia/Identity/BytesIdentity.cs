using System.Security.Cryptography;

namespace Apia.Identity;

/// <summary>An identity of bytes by their hash.</summary>
public sealed class BytesIdentity()
    : IdentityEnvelope<byte[]>(
        new AsIdentity<byte[]>(bytes =>
            new Guid(
                SHA256
                    .HashData(bytes)
                    .AsSpan(0, 16)
            )
        )
    );
