using System.Linq.Expressions;
using OneOf;

namespace Apia.Identity;

/// <summary>
/// Envelope for Identities
/// </summary>
public abstract class IdentitiesEnvelope : IIdentities
{
    private readonly IIdentities inner;

    /// <summary>The identities that answer as the ones given.</summary>
    public IdentitiesEnvelope(IIdentities inner) => this.inner = inner;

    public OneOf<Expression<Func<T, Guid>>, None> Identity<T>() => inner.Identity<T>();
}
