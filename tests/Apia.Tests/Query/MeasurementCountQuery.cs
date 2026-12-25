using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of measurements.</summary>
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
    /// <summary>No values.</summary>
    public sealed record Terms;
}
