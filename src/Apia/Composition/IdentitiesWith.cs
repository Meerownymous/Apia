using System.Linq.Expressions;
using Apia.Identity;
using OneOf;

namespace Apia.Composition;

/// <summary>
/// The given identities combined with the identity of one more entity type, stated as a call to that identity.
/// </summary>
public sealed class IdentitiesWith<TEntity>(IIdentities inner, IIdentity<TEntity> identity)
    : IIdentities
{
    private readonly Expression<Func<TEntity, Guid>> called = entity => identity.Of(entity);

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>()
        => called is Expression<Func<T, Guid>> stated
            ? OneOf<Expression<Func<T, Guid>>, None>.FromT0(stated)
            : inner.Identity<T>();
}
