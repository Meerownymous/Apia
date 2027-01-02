using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Creation;

/// <summary>Unacceptable if the wish has no text.</summary>
public sealed class BlankText()
    : CraftEnvelope<PostCreation.Wish, IOptional<OneOf<Done, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostCreation.Wish, OneOf<Done, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Text),
            _ => new Unacceptable("A post needs a text.")
        )
    );
