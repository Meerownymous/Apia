using System.Text;
using Apia.Identity;

namespace Apia.Memory.Branch.Commit;

/// <summary>An identity of types by their name and namespace, the same in every version of their assemblies.</summary>
public sealed class TypeNameIdentity()
    : IdentityEnvelope<Type>(type =>
        new HashIdentity()
            .Of(
                // Printed, a type made of others names them free of their assemblies, which its FullName spells out.
                Encoding.UTF8.GetBytes($"{type}")
            )
    );
