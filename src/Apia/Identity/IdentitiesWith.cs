using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// The given identities combined with the identity of one more entity type, stated as a call to that identity.
/// </summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly Expression<Func<TEntity, Guid>> id = entity => identity.Of(entity);

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() =>
        id is Expression<Func<T, Guid>> stated
            ? stated
            : inner.Identity<T>();
}
