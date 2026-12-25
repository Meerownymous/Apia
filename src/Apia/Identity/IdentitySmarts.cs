using System.Linq.Expressions;

namespace Apia.Identity;

/// <summary>
/// Fluent composition of <see cref="IIdentities"/>:
/// <c>new EmptyIdentities().With&lt;Post&gt;(post => post.PostId).With(new LikeIdentity())</c>.
/// </summary>
public static class IdentitySmarts
{
    /// <summary>These identities and the identity of one more entity.</summary>
    public static IIdentities With<T>(this IIdentities identities, IIdentity<T> identity) =>
        new IdentitiesWith<T>(identities, identity);

    /// <summary>These identities and one more entity, whose id is the given member.</summary>
    public static IIdentities With<T>(this IIdentities identities, Expression<Func<T, Guid>> member) =>
        new JoinedIdentities(
            identities,
            new EntityIdentities<T>(member)
        );
}
