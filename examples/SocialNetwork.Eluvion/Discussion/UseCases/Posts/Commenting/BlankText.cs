using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using Tonga;

namespace SocialNetwork.Eluvion.Discussion.UseCases.Posts.Commenting;

/// <summary>Unacceptable if the wish has no text.</summary>
public sealed class BlankText()
    : CraftEnvelope<PostCommenting.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<PostCommenting.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Text),
            _ => new Unacceptable("A comment needs a text.")
        )
    );
