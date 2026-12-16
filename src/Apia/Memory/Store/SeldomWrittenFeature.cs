using Apia.Identity;
using Apia.Memory.Blueprint;

namespace Apia.Memory.Store;

/// <summary>
/// The feature of an entity that is seldom written, whose reads a memory answers again until a commit writes it.
/// </summary>
public sealed class SeldomWrittenFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Decorated<T>(IStores stores, ICommitCounts counts) => new RememberingStores<T>(stores, counts);
}
