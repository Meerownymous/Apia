using System.Linq.Expressions;
using Apia.Identity;

namespace Apia.Composition;

/// <summary>
/// Fluent composition of <see cref="IIdentities"/>:
/// <c>new EmptyIdentities().With&lt;Post&gt;(post => post.PostId).With(new LikeIdentity())</c>.
/// </summary>
public static class IdentitySmarts
{
    /// <summary>
    /// These identities, extended by the identity of one more entity type; add one for every type the memory
    /// stores.
    /// </summary>
    public static IIdentities With<T>(this IIdentities identities, IIdentity<T> identity) =>
        new IdentitiesWith<T>(identities, identity);

    /// <summary>
    /// These identities, extended by one more entity type whose id the given member holds, which every backend,
    /// Postgres included, takes from here.
    /// </summary>
    public static IIdentities With<T>(this IIdentities identities, Expression<Func<T, Guid>> member) =>
        new JoinedIdentities(
            identities,
            new IdentityFor<T>(member)
        );
}
