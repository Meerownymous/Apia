using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Apia.Memory.Branch.Commit;

/// <summary>The id of one of the records an entity type's commits are spread across: the record of this number, for the type a <see cref="NamedTypeId"/> names.</summary>
public sealed class TypeRecordId(int number)
    : IdentityEnvelope<Guid>(type =>
        new Guid(
            SHA256
                .HashData(
                    Encoding.UTF8.GetBytes($"{type:N}/{number}")
                )
                .AsSpan(0, 16)
        )
    );
