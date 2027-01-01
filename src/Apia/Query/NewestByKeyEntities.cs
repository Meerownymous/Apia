using Apia.Memory;

namespace Apia.Query;

/// <summary>For each key, the entities after the start and the newest one until then, newest first.</summary>
// Among equal moments, the last of the given entities is the newest.
public sealed class NewestByKeyEntities<T>(IAsyncEnumerable<T> entities, NewestByKeyTerms<T> terms) : IAsyncEnumerable<T>
{
    /// <summary>Selection from the entities of a recall.</summary>
    public NewestByKeyEntities(IRecall recall, NewestByKeyTerms<T> terms)
        : this(
            recall.Entities<T>()
                .Matching(terms.IsAsked),
            terms
        )
    {
    }

    public async IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var moment = terms.Moment.Compile();
        var newestFirst = await entities.Reverse()
            .OrderByDescending(moment)
            .ToListAsync(cancellationToken);
        var later = newestFirst.TakeWhile(entity => moment(entity) > terms.Start)
            .ToList();
        foreach (var entity in later)
            yield return entity;
        foreach (var entity in
            newestFirst.Skip(later.Count)
                .DistinctBy(terms.Key.Compile())
        )
            yield return entity;
    }
}
