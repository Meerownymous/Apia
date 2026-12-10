using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="MeasurementCountQuery"/> answering the given count.</summary>
public sealed class GivenMeasurementCountWarp(int count) : IProjectionWarp<MeasurementCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Measurement)];

    public Task<int> Result(MeasurementCountQuery query, IRecall recall) => Task.FromResult(count);
}
