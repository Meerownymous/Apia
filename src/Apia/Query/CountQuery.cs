using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>Number of entities that satisfy all conditions.</summary>
public sealed class CountQuery<T>(params Expression<Func<T, bool>>[] conditions)
    : ProjectionQueryEnvelope<int>(
#pragma warning disable APIA6001_ForeignTerms
        new TermedProjectionQuery<ICountTerms, int>(
#pragma warning restore APIA6001_ForeignTerms
            new MatchingCountTerms<T>(conditions),
            (terms, recall) =>
                terms.Number(new RecallEntityCounts(recall))
        )
    )
{
    public override string ToString() =>
        $"CountQuery {{ Entity = {typeof(T)}, Conditions = [{string.Join<Expression>(", ", conditions)}] }}";
}
