using OneOf;

namespace Apia.Identity;

/// <summary>Identities that know no entity.</summary>
public sealed class EmptyIdentities : IIdentities
{
    public OneOf<EntityId<T>, None> Identity<T>() => new None(typeof(T));
}
