using Apia.Memory;

namespace Apia.Query;

/// <summary>Projection query without values, answered by the query itself or by a warp for <see cref="NoTerms{TQuery}"/>.</summary>
public sealed class UntermedProjectionQuery<TQuery, T>(Func<IRecall, Task<T>> recallAsResult)
    : ProjectionQueryEnvelope<T>(
        new TermedProjectionQuery<NoTerms<TQuery>, T>(
            new NoTerms<TQuery>(),
            (_, recall) => recallAsResult(recall)
        )
    );
