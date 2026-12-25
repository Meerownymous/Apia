using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>The given identity, which notes every id that it reads from an entity.</summary>
public sealed class IdNotingIdentity<T>(IIdentity<T> inner, List<Guid> resolvedIds) : IdentityEnvelope<T>(
    new AsIdentity<T>(entity =>
        Noted(
            inner.Of(entity),
            resolvedIds
        )
    )
)
{
    /// <summary>This id, once it is noted.</summary>
    private static Guid Noted(Guid id, List<Guid> resolvedIds)
    {
        resolvedIds.Add(id);
        return id;
    }
}
