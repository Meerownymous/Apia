using Apia.Identity;

namespace Timelines.UseCases.Photos;

/// <summary>The identity of a photo: the post it belongs to.</summary>
public sealed class PhotoIdentity() : IdentityEnvelope<Photo>(photo => photo.PostId);
