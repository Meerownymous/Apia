using Apia.Memory.Store;

namespace Apia.Tests.Identity;

/// <summary>Ids, sorted by their 32 hexadecimal digits.</summary>
public sealed class AscendingIds(IEnumerable<Guid> ids)
    : ReadOnlyCollectionEnvelope<Guid>(() =>
        ids.OrderBy(id => id.ToString("N"), StringComparer.Ordinal)
            .ToList()
    )
{
    /// <summary>New ids, as many as given.</summary>
    public AscendingIds(int count)
        : this(
            Enumerable.Range(0, count)
                .Select(_ => Guid.NewGuid())
        )
    {
    }
}
