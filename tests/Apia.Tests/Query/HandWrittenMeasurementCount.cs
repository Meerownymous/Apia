using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="MeasurementCountQuery"/>, standing in for a counting statement.</summary>
public sealed class HandWrittenMeasurementCount(int count) : IProjectionWarp<MeasurementCountQuery, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Measurement)];

    public Task<int> Result(MeasurementCountQuery query, IRecall recall) => Task.FromResult(count);
}
