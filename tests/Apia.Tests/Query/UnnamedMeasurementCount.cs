using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// How many measurements there are, counted by a projection that names posts as the types it reads.
/// The read it makes stands outside what it named, which is the mistake a query's declaration catches.
/// </summary>
public sealed class UnnamedMeasurementCount : IProjectionQuery<int>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public async Task<int> Result(IRecall recall) => await recall.Vault<Measurement>().All().CountAsync();
}
