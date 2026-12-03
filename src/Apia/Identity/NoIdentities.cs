using OneOf;

namespace Apia.Identity;

/// <summary>The identities of no entity type at all. The root a composition extends with <c>With</c>.</summary>
public sealed class NoIdentities : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>() => new None();
}
