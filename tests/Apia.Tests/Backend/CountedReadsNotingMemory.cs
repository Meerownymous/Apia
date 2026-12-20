using Apia.Memory;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Counting;

namespace Apia.Tests.Backend;

/// <summary>A fresh memory whose posts are seldom written, noting the counted reads of their stores.</summary>
public sealed class CountedReadsNotingMemory(IFreshMemories memories, List<ICountedReads> notedReads)
    : MemoryEnvelope(() =>
        memories.Memory(
            new EmptyWarps(),
            [
                new SeldomWrittenFeature(),
                new CountedReadsNotingFeature(notedReads)
            ]
        )
    );
