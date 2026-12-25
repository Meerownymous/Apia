using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the number of posts and measurements together.</summary>
// It asks <see cref="MeasurementCountQuery"/> for the measurements.
public sealed class TotalCountQuery() : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<TotalCountQuery.Terms, int>(
        new Terms(),
        async (_, recall) =>
            await recall.Entities<Post>()
                .All()
                .CountAsync() + await recall.Projection(new MeasurementCountQuery())
    )
)
{
    /// <summary>No values, for the query always counts every post and measurement.</summary>
    public sealed record Terms;
}
