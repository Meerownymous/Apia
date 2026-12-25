using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a photo: its MediumId.</summary>
public sealed class PhotoIdentity() : IdentityEnvelope<Photo>(entity => entity.MediumId);
