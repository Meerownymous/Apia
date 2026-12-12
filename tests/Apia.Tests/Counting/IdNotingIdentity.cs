using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>The given identity, noting every id it resolves.</summary>
public sealed class IdNotingIdentity<T>(IIdentity<T> inner, List<Guid> resolvedIds) : IdentityEnvelope<T>(
    new AsIdentity<T>(entity =>
        Noted(
            inner.Of(entity),
            resolvedIds
        )
    )
)
{
    /// <summary>That id, once it stands among the resolved ones.</summary>
    private static Guid Noted(Guid id, List<Guid> resolvedIds)
    {
        resolvedIds.Add(id);
        return id;
    }
}
