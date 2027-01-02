using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Commenting;

/// <summary>Unacceptable if the wish has no text.</summary>
public sealed class BlankText()
    : CraftEnvelope<PostCommenting.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostCommenting.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Text),
            _ => new Unacceptable("A comment needs a text.")
        )
    );
