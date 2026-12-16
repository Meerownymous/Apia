using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>
/// The feature of a seldom written entity, whose store answers a read again while the commit count of the entity stands.
/// </summary>
public sealed class SeldomWrittenFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICommitCounts counts) => new RememberingStores<T>(stores, counts);
}
