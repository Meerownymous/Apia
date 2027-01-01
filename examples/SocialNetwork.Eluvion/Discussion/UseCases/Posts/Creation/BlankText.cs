using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Creation;

/// <summary>Unacceptable if the wish has no text.</summary>
public sealed class BlankText()
    : CraftEnvelope<PostCreation.Wish, IOptional<OneOf<Success, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostCreation.Wish, OneOf<Success, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Text),
            _ => new Unacceptable("A post needs a text.")
        )
    );
