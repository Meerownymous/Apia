using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// Envelope for Identities
/// </summary>
public abstract class IdentitiesEnvelope : IIdentities
{
    private readonly Lazy<IIdentities> inner;

    /// <summary>The identities that answer as the ones given.</summary>
    public IdentitiesEnvelope(IIdentities inner) : this(() => inner) { }

    /// <summary>The identities that answer as the ones the given function composes, once, when they are first asked.</summary>
    public IdentitiesEnvelope(Func<IIdentities> inner) => this.inner = new Lazy<IIdentities>(inner);

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => inner.Value.Identity<T>();
}
