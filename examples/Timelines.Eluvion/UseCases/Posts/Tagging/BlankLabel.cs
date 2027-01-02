using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace Timelines.Eluvion.UseCases.Posts.Tagging;

/// <summary>Unacceptable if the wish has no label.</summary>
public sealed class BlankLabel()
    : CraftEnvelope<PostTagging.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostTagging.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Label),
            _ => new Unacceptable("A tag needs a label.")
        )
    );
