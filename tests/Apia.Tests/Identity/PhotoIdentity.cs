using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a photo, which is its MediumId.</summary>
public sealed class PhotoIdentity() : IdentityEnvelope<Photo>(entity => entity.MediumId);
