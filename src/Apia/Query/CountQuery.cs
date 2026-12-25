using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>A query for the number of entities that satisfy all given conditions.</summary>
public sealed class CountQuery<T>(params Expression<Func<T, bool>>[] conditions)
    : ProjectionQueryEnvelope<int>(
        // One warp counts every kind of entity. So the terms know the entity and lie outside the query.
#pragma warning disable APIA6001
        new TermedProjectionQuery<ICountTerms, int>(
#pragma warning restore APIA6001
            new MatchingCountTerms<T>(conditions),
            (terms, recall) =>
                terms.Number(new RecallEntityCounts(recall))
        )
    )
{
    public override string ToString() =>
        $"CountQuery {{ Entity = {typeof(T)}, Conditions = [{string.Join<Expression>(", ", conditions)}] }}";
}
