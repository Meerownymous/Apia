using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="MeasurementCount"/>, standing in for a counting statement.</summary>
public sealed class HandWrittenMeasurementCount(int count) : IProjectionWarp<MeasurementCount, int>
{
    public IEnumerable<Type> ReadTypes() => [typeof(Measurement)];

    public Task<int> Result(MeasurementCount query, IRecall recall, IConditions conditions) => Task.FromResult(count);
}
