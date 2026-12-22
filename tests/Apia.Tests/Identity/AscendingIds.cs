using Apia.Memory.Store;

namespace Apia.Tests.Identity;

/// <summary>The given ids, ascending as their 32 hexadecimal digits compare.</summary>
public sealed class AscendingIds(IEnumerable<Guid> ids)
    : ReadOnlyCollectionEnvelope<Guid>(() =>
        ids.OrderBy(id => id.ToString("N"), StringComparer.Ordinal)
            .ToList()
    )
{
    /// <summary>As many fresh ids.</summary>
    public AscendingIds(int count)
        : this(
            Enumerable.Range(0, count)
                .Select(_ => Guid.NewGuid())
        )
    {
    }
}
