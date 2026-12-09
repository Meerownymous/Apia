using Apia.Composition;
using Apia.Identity;

namespace Apia.Blobs;

/// <summary>The given identities, extended by the ids the details of the given blob types are kept under.</summary>
public sealed class BlobIdentities(IBlobs blobs, IIdentities inner)
    : IdentitiesEnvelope(() =>
        new JoinedIdentities(
            inner,
            blobs.Identities()
        )
    );
