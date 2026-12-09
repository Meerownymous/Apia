using Apia.Blobs;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Blobs;

/// <summary>The given memory, keeping the blobs of the example entities as well: posters and invoice scans.</summary>
public sealed class ExampleBlobMemory(IContents contents, IWarps warps, IMemory inner) : MemoryEnvelope(
    new BlobMemory<Scan>(
        contents,
        warps,
        new BlobMemory<Poster>(contents, warps, inner)
    )
);
