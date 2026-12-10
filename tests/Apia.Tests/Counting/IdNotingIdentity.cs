using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>The given identity, noting every id it resolves.</summary>
public sealed class IdNotingIdentity<T>(IIdentity<T> inner, List<Guid> resolved) : IdentityEnvelope<T>(
    entity =>
        Noted(
            inner.Of(entity),
            resolved
        )
)
{
    /// <summary>That id, once it stands among the resolved ones.</summary>
    private static Guid Noted(Guid id, List<Guid> resolved)
    {
        resolved.Add(id);
        return id;
    }
}
