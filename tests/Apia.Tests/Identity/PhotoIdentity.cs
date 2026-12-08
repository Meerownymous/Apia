using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class PhotoIdentity() : IdentityEnvelope<Photo>(entity => entity.MediumId);
