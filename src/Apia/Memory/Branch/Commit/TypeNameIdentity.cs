using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Apia.Memory.Branch.Commit;

/// <summary>An identity of types by their full name, the same in every process.</summary>
public sealed class TypeNameIdentity()
    : IdentityEnvelope<Type>(type =>
        new Guid(
            SHA256
                .HashData(
                    // The BCL names a generic parameter with a null FullName; such a type is never an entity type.
                    Encoding.UTF8.GetBytes(type.FullName ?? type.Name)
                )
                .AsSpan(0, 16)
        )
    );
