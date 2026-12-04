using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many measurements there are, counted through the vault of the type it names.</summary>
public sealed class MeasurementCount : IProjectionQuery<int>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Measurement) };

    public async Task<int> Result(IRecall recall) => await recall.Vault<Measurement>().All().CountAsync();
}
