using System.Security.Cryptography;
using System.Text;
using Apia.Identity;

namespace Apia.Memory.Branch.Commit;

/// <summary>An identity that makes a further id of an id, one for each number.</summary>
public sealed class NumberedIdentity(int number)
    : IdentityEnvelope<Guid>(id =>
        new Guid(
            SHA256
                .HashData(
                    Encoding.UTF8.GetBytes($"{id:N}/{number}")
                )
                .AsSpan(0, 16)
        )
    );
