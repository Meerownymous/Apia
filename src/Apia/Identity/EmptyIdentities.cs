using OneOf;

namespace Apia.Identity;

/// <summary>Identities holding nothing yet, the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyIdentities : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>() => new None();
}
