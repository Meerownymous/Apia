using Apia.Memory.Blobs;
using Apia.Tests.Entities;

namespace Apia.Tests.Scope;

/// <summary>A blob with a scan that the given owner has.</summary>
public sealed class ScanBlob(Guid ownerId)
    : BlobEnvelope<Scan>(
        new AsBlob<Scan>(
            new Scan(Guid.NewGuid(), ownerId),
            new GivenContent(
                new MemoryStream([1])
            )
        )
    );
