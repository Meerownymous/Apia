using System.Security.Cryptography;

namespace Apia.Identity;

/// <summary>Identity of bytes, the same for equal bytes.</summary>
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
