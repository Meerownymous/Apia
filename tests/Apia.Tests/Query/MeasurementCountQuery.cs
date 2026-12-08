using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many measurements there are, counted through the entities of the type it names.</summary>
public sealed class MeasurementCountQuery() : ProjectionQueryEnvelope<int>(
    async recall =>
        await recall.All<Measurement>()
            .CountAsync()
);
