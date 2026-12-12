namespace Apia.Memory.Entities;

/// <summary>
/// The entities of the given stream, those under a replaced id left out, and the queued ones, ascending by the given
/// id; stream and queue come ascending by id, and a queued entity leaves the queue as it streams.
/// </summary>
public sealed class JoinedStream<T>(
    IAsyncEnumerable<T> stream,
    Func<T, Guid> entityAsId,
    IReadOnlySet<Guid> replacedIds,
    Queue<T> joining
)
    : IAsyncEnumerable<T>
{
    public async IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        await using var streamed = stream.GetAsyncEnumerator(cancellationToken);
        var streaming = await Standing(streamed);
        // Each step yields the lower of the two fronts: the queued entity where the stream is at its end or behind it.
        while (streaming || joining.Count > 0)
        {
            var queued = !streaming || joining.TryPeek(out var next) && entityAsId(next) < entityAsId(streamed.Current);
            yield return queued ? joining.Dequeue() : streamed.Current;
            streaming = queued ? streaming : await Standing(streamed);
        }
    }

    /// <summary>Whether the stream stands at a further entity, past those under a replaced id.</summary>
    private async ValueTask<bool> Standing(IAsyncEnumerator<T> streamed)
    {
        var standing = await streamed.MoveNextAsync();
        while (standing && Replaced(streamed.Current))
            standing = await streamed.MoveNextAsync();
        return standing;
    }

    /// <summary>Whether the entity's id is among the replaced ones.</summary>
    private bool Replaced(T entity) =>
        replacedIds.Contains(
            entityAsId(entity)
        );
}
