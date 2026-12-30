using Apia.File;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Tests.Entities;

namespace Apia.Tests.File;

/// <summary>Memory in a directory, with seldom written posts.</summary>
public sealed class SeldomWrittenFileMemory(string directory)
    : MemoryEnvelope(
        new FileMemory(
            directory,
            new EntityBlueprint<Post>(post => post.PostId)
                .SeldomWritten()
        )
    );
