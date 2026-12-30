using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Backend;

/// <summary>Memory with seldom written posts and a feature that notes the reads of the stored posts.</summary>
// Reads that are answered from the kept entities aren't noted.
public sealed class SeldomWrittenPostMemory(IFreshMemories memories, IFeature notingFeature)
    : MemoryEnvelope(() =>
        WithRecallAskedFirst(
            memories.Memory(
                new EmptyWarps(),
                [
                    notingFeature,
                    new SeldomWrittenFeature()
                ]
            )
        )
    )
{
    private static IMemory WithRecallAskedFirst(IMemory memory)
    {
        memory.Recall()
            .Entities<Post>();
        return memory;
    }
}
