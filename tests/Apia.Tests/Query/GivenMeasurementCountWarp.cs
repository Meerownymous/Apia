using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="MeasurementCountQuery"/> answering the given count.</summary>
public sealed class GivenMeasurementCountWarp(int count) : ProjectionWarpEnvelope<MeasurementCountQuery.Terms, int>(
    (_, _) => Task.FromResult(count),
    scopes => scopes.Covers<Measurement>()
);
