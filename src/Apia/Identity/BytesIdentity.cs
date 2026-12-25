using System.Security.Cryptography;

namespace Apia.Identity;

/// <summary>An identity that makes an id from the hash of the bytes.</summary>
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
