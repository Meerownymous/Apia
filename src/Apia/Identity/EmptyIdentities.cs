using OneOf;

namespace Apia.Identity;

/// <summary>An empty collection of identities, holding no entity type yet. The root a composition extends with <c>With</c>.</summary>
public sealed class EmptyIdentities : IIdentities
{
    public OneOf<IIdentity<T>, None> Identity<T>() => new None();
}
