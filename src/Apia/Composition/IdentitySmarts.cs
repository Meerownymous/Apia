using Apia.Identity;

namespace Apia.Composition;

/// <summary>Fluent composition of <see cref="IIdentities"/> out of <see cref="IdentityWith{TEntity}"/>.</summary>
public static class IdentitySmarts
{
    /// <summary>These identities, extended by the given one.</summary>
    public static IIdentities With<T>(this IIdentities identities, IIdentity<T> identity)
        => new IdentityWith<T>(identities, identity);
}
