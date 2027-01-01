using Apia.Memory;

namespace Apia.Query;

/// <summary>For each key, the entities after the start and the newest one until then, newest first.</summary>
// The given entities are sorted already, the newest first.
public sealed class NewestByKeyEntities<T>(IAsyncEnumerable<T> newestFirst, NewestByKeyTerms<T> terms) : IAsyncEnumerable<T>
{
    /// <summary>Selection from the entities of a recall.</summary>
    // A recall gives its entities by id. Reversed, the highest id comes first among equal moments.
    public NewestByKeyEntities(IRecall recall, NewestByKeyTerms<T> terms)
        : this(
            recall.Entities<T>()
                .Matching(terms.IsAsked)
                .Reverse()
                .OrderByDescending(terms.Moment.Compile()),
            terms
        )
    {
    }

    public async IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var moment = terms.Moment.Compile();
        var key = terms.Key.Compile();
        var foundKeys = new HashSet<object>();
        await foreach (var entity in newestFirst.WithCancellation(cancellationToken))
            if (moment(entity) > terms.Start || foundKeys.Add(key(entity)))
                yield return entity;
    }
}
