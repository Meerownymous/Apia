using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Backend;

/// <summary>Memory whose posts are seldom written, with a feature that notes the reads of the stored posts.</summary>
// Reads answered by the kept entities are not noted.
public sealed class SeldomWrittenPostMemory(IFreshMemories memories, IFeature notingFeature)
    : MemoryEnvelope(() =>
        AskedForPosts(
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
    /// <summary>Memory, asked for its posts once.</summary>
    private static IMemory AskedForPosts(IMemory memory)
    {
        // A feature gets the store of its entity on the first use. Asking the recall first makes it note the reads of
        // the recall before those of a commit.
        memory.Recall()
            .Entities<Post>();
        return memory;
    }
}
