using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>For each key, the entities after the start and the newest one until then, newest first.</summary>
// Among equal moments, the highest id is the newest.
public sealed class NewestByKeyQuery<T, TKey>(
    Expression<Func<T, TKey>> key,
    TKey[] keys,
    Expression<Func<T, DateTimeOffset>> moment,
    DateTimeOffset start
)
    : AggregateQueryEnvelope<T>(
#pragma warning disable APIA6001_ForeignTerms
        new TermedAggregateQuery<NewestByKeyTerms<T>, T>(
#pragma warning restore APIA6001_ForeignTerms
            new NewestByKeyTerms<T>(
                BoxedKey(key),
                keys.Distinct()
                    .ToArray(),
                HasAnyKey(key, keys),
                moment,
                start
            ),
            (terms, recall) => new NewestByKeyEntities<T>(recall, terms)
        )
    )
{
    /// <summary>Only the newest entity for each key.</summary>
    public NewestByKeyQuery(Expression<Func<T, TKey>> key, TKey[] keys, Expression<Func<T, DateTimeOffset>> moment)
        : this(key, keys, moment, DateTimeOffset.MaxValue)
    {
    }

    public override string ToString() =>
        $"NewestByKeyQuery {{ Entity = {typeof(T)}, Key = {key}, Keys = [{string.Join(", ", keys)}], Moment = {moment}, Start = {start:O} }}";

    private static Expression<Func<T, object>> BoxedKey(Expression<Func<T, TKey>> key) =>
        Expression.Lambda<Func<T, object>>(
            Expression.Convert(key.Body, typeof(object)),
            key.Parameters
        );

    private static Expression<Func<T, bool>> HasAnyKey(Expression<Func<T, TKey>> key, TKey[] keys) =>
        Expression.Lambda<Func<T, bool>>(
            Expression.Call(
                typeof(Enumerable),
                nameof(Enumerable.Contains),
                [typeof(TKey)],
                Expression.Constant(keys),
                key.Body
            ),
            key.Parameters
        );
}
