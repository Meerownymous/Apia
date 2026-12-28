using Apia.Identity;

namespace Apia.Tests.Counting;

/// <summary>Identity that notes every id it reads from an entity.</summary>
public sealed class IdNotingIdentity<T>(IIdentity<T> inner, List<Guid> resolvedIds) : IdentityEnvelope<T>(
    new AsIdentity<T>(entity =>
        NoteId(
            inner.Of(entity),
            resolvedIds
        )
    )
)
{
    private static Guid NoteId(Guid id, List<Guid> resolvedIds)
    {
        resolvedIds.Add(id);
        return id;
    }
}
