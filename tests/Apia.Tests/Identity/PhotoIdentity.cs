using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a photo, given by its medium id.</summary>
public sealed class PhotoIdentity() : IdentityEnvelope<Photo>(entity => entity.MediumId);
