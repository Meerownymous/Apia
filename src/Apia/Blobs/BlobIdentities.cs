using Apia.Composition;
using Apia.Identity;

namespace Apia.Blobs;

/// <summary>The given identities, extended by the ids of the given blob types and of their heads.</summary>
public sealed class BlobIdentities(IBlobs blobs, IIdentities inner)
    : IdentitiesEnvelope(() =>
        new JoinedIdentities(
            inner,
            blobs.Identities()
        )
    );
