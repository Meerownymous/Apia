using Eluvion.Craft;
using OneOf;
using Replycate;
using Timelines.UseCases.Posts;
using Tonga;

namespace Timelines.Eluvion.UseCases.Timelines.Posting;

/// <summary>Unacceptable if a link is no web address, or a place or a text has no words.</summary>
public sealed class UnfitText()
    : CraftEnvelope<TimelinePosting.Wish, IOptional<OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<TimelinePosting.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish => !FitsKind(wish),
            wish => new Unacceptable($"A {wish.Kind} cannot be remembered from \"{wish.Text}\".")
        )
    )
{
    private static bool FitsKind(TimelinePosting.Wish wish) =>
        wish.Kind == PostKind.Link
            ? Uri.TryCreate(wish.Text, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https"
            : !string.IsNullOrWhiteSpace(wish.Text);
}
