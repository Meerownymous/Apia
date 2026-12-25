using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A query for the number of measurements.</summary>
public sealed class MeasurementCountQuery() : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<MeasurementCountQuery.Terms, int>(
        new Terms(),
        async (_, recall) =>
            await recall.Entities<Measurement>()
                .All()
                .CountAsync()
    )
)
{
    /// <summary>No values, for the query always counts every measurement.</summary>
    public sealed record Terms;
}
