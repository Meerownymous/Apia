using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace Timelines.Eluvion.UseCases.Timelines.ImagePosting;

/// <summary>Unacceptable if the media type in the wish is no image that a browser shows safely.</summary>
public sealed class UnsafeImage()
    : CraftEnvelope<TimelineImagePosting.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<TimelineImagePosting.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => wish.MediaType is not ("image/jpeg" or "image/png" or "image/gif" or "image/webp" or "image/avif"),
            wish => new Unacceptable($"An image cannot be remembered from raw data in {wish.MediaType}.")
        )
    );
