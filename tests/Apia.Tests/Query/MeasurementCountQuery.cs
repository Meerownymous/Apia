using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of measurements.</summary>
public sealed class MeasurementCountQuery() : ProjectionQueryEnvelope<int>(
    new UntermedProjectionQuery<MeasurementCountQuery, int>(async recall =>
        await recall.Entities<Measurement>()
            .All()
            .CountAsync()
    )
);
