using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts there are, added to the measurements <see cref="MeasurementCount"/> counts.</summary>
public sealed class AskedMeasurementCount : IProjectionQuery<int>
{
    public async Task<int> Result(IRecall recall)
        => await recall.Vault<Post>().All().CountAsync() + await recall.Projection(new MeasurementCount());
}
