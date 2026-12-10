using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>Identities that answer as the ones the given function makes, once, when first asked.</summary>
public abstract class IdentitiesEnvelope(Func<IIdentities> inner) : IIdentities
{
    private readonly Lazy<IIdentities> inner = new(inner);

    /// <summary>The identities that answer as the ones given.</summary>
    public IdentitiesEnvelope(IIdentities inner) : this(() => inner) { }

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => inner.Value.Identity<T>();
}
