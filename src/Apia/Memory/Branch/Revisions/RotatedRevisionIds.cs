using System.Collections;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Revision ids, each enumeration starts one id further than the last.</summary>
public sealed class RotatedRevisionIds(IReadOnlyCollection<Guid> ids) : IEnumerable<Guid>
{
    // Each process starts at a random id, so two of them seldom renew the same revision at once.
    private readonly Lazy<int> start = new(() => Random.Shared.Next(ids.Count));
    private int turn;

    public IEnumerator<Guid> GetEnumerator() =>
        Rotated(
            ids,
            (int)((uint)(start.Value + Interlocked.Increment(ref turn)) % (uint)ids.Count)
        ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Ids from the position on, then those before it.</summary>
    private static IEnumerable<Guid> Rotated(IReadOnlyCollection<Guid> ids, int position) =>
        ids.Skip(position)
            .Concat(
                ids.Take(position)
            );
}
