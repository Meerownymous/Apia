namespace Apia.Memory.Entities;

/// <summary>Fluent composition of a <see cref="JoinedStream{T}"/>.</summary>
public static class JoinedSmarts
{
    /// <summary>
    /// The entities of this stream, those under a replaced id left out, joined with the queued ones, ascending by the
    /// given id, as <see cref="JoinedStream{T}"/> streams them.
    /// </summary>
    public static IAsyncEnumerable<T> Joined<T>(
        this IAsyncEnumerable<T> stream,
        Func<T, Guid> entityAsId,
        IReadOnlySet<Guid> replacedIds,
        Queue<T> joining
    ) =>
        new JoinedStream<T>(stream, entityAsId, replacedIds, joining);
}
