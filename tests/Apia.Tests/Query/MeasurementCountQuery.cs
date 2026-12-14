using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many measurements there are.</summary>
public sealed class MeasurementCountQuery() : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<MeasurementCountQuery.Terms, int>(
        new Terms(),
        async (_, recall) =>
            await recall.All<Measurement>()
                .CountAsync()
    )
)
{
    /// <summary>No value: the query counts every measurement.</summary>
    public sealed record Terms;
}
