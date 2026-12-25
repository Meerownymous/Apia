using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of posts and measurements together.</summary>
// Asks <see cref="MeasurementCountQuery"/> for the measurements.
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
    /// <summary>No values.</summary>
    public sealed record Terms;
}
