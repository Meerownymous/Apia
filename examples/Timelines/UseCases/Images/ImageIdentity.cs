using Apia.Identity;

namespace Timelines.UseCases.Images;

/// <summary>Identity of an image: its ImageId.</summary>
public sealed class ImageIdentity() : IdentityEnvelope<Image>(image => image.ImageId);
