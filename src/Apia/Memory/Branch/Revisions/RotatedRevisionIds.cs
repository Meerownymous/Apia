using System.Collections;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The given revision ids, each enumeration beginning one further along than the one before.</summary>
public sealed class RotatedRevisionIds(IReadOnlyCollection<Guid> ids) : IEnumerable<Guid>
{
    // Memories in other processes begin elsewhere, so that their commits seldom renew the same revision at once.
    private readonly Lazy<int> start = new(() => Random.Shared.Next(ids.Count));
    private int turn;

    public IEnumerator<Guid> GetEnumerator() =>
        Rotated(
            ids,
            (int)((uint)(start.Value + Interlocked.Increment(ref turn)) % (uint)ids.Count)
        ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>The ids, the one at the position first and the ones before it last.</summary>
    private static IEnumerable<Guid> Rotated(IReadOnlyCollection<Guid> ids, int position) =>
        ids.Skip(position)
            .Concat(
                ids.Take(position)
            );
}
