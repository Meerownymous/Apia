using Apia.Identity;

namespace Timelines.UseCases.Images;

/// <summary>The identity of an image: its own id.</summary>
public sealed class ImageIdentity() : IdentityEnvelope<Image>(image => image.ImageId);
