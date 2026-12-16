using Apia.Memory.Store;

namespace Apia.Tests.Backend;

/// <summary>Memories in the process, their posts seldom written.</summary>
public sealed class RememberedPostRamMemories() : FreshMemoriesEnvelope(
    new FreshRamMemories([new SeldomWrittenFeature()])
);
