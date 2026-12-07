using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class PhotoId() : IdentityEnvelope<Photo>(
    new AsIdentity<Photo>(entity => entity.MediumId)
);
