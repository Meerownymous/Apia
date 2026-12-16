using Apia.Memory.Store;

namespace Apia.Tests.Backend;

/// <summary>Memories in files, each under a directory of its own, their posts seldom written.</summary>
public sealed class RememberedPostFileMemories() : FreshMemoriesEnvelope(
    new FreshFileMemories([new SeldomWrittenFeature()])
);
