using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>The given identity, recording every id it resolves.</summary>
public sealed class RecordedIdentity<T>(IIdentity<T> inner, List<Guid> resolved) : IdentityEnvelope<T>(
    entity =>
        Recorded(
            inner.Of(entity),
            resolved
        )
)
{
    /// <summary>That id, once it stands among the resolved ones.</summary>
    private static Guid Recorded(Guid id, List<Guid> resolved)
    {
        resolved.Add(id);
        return id;
    }
}
