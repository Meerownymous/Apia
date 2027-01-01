using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>Values that a <see cref="NewestByKeyQuery{T,TKey}"/> asks with.</summary>
public sealed record NewestByKeyTerms<T>(
    Expression<Func<T, object>> Key,
    Array Keys,
    Expression<Func<T, bool>> IsAsked,
    Expression<Func<T, DateTimeOffset>> Moment,
    DateTimeOffset Start
);
