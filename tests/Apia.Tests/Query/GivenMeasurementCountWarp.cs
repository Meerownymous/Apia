using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="MeasurementCountQuery"/> answering the given count.</summary>
public sealed class GivenMeasurementCountWarp(int count) : IProjectionWarp<MeasurementCountQuery, int>
{
    public bool HoldsWithin(IScopes scopes) => !scopes.Covers<Measurement>();

    public Task<int> Result(MeasurementCountQuery query, IRecall recall) => Task.FromResult(count);
}
