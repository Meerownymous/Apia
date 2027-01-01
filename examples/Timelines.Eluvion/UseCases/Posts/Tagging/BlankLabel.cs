using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using Tonga;

namespace Timelines.Eluvion.UseCases.Posts.Tagging;

/// <summary>Unacceptable if the wish has no label.</summary>
public sealed class BlankLabel()
    : CraftEnvelope<PostTagging.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostTagging.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Label),
            _ => new Unacceptable("A tag needs a label.")
        )
    );
