using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Apia.Memory.Branch.Commit;

/// <summary>The id an entity type's <see cref="TypeCommit"/> records name it by, the same in every process for one full type name.</summary>
public sealed class NamedTypeId()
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
