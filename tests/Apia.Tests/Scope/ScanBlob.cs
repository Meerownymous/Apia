using Apia.Memory.Blobs;
using Apia.Tests.Entities;

namespace Apia.Tests.Scope;

/// <summary>Blob with a scan of an owner.</summary>
public sealed class ScanBlob(Guid ownerId)
    : BlobEnvelope<Scan>(
        new AsBlob<Scan>(
            new Scan(Guid.NewGuid(), ownerId),
            new GivenContent(
                new MemoryStream([1])
            )
        )
    );
