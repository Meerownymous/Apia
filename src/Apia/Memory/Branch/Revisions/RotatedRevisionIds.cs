using System.Collections;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Revision ids, where each enumeration starts one id after the previous one.</summary>
public sealed class RotatedRevisionIds(IReadOnlyCollection<Guid> ids) : IEnumerable<Guid>
{
    private readonly Lazy<int> start = new(() => Random.Shared.Next(ids.Count));
#pragma warning disable SNIP1030_MutableState
    private int turn;
#pragma warning restore SNIP1030_MutableState

    public IEnumerator<Guid> GetEnumerator() =>
        RotatedFrom(
            ids,
            (int)((uint)(start.Value + Interlocked.Increment(ref turn)) % (uint)ids.Count)
        ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<Guid> RotatedFrom(IReadOnlyCollection<Guid> ids, int position) =>
        ids.Skip(position)
            .Concat(
                ids.Take(position)
            );
}
