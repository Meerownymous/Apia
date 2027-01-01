using Timelines.UseCases.Posts;
using Tonga.Text;

namespace Timelines.Eluvion.UseCases.Posts;

/// <summary>Kind of the first image or video in a post, or the kind of its text.</summary>
public sealed class ShownKindText(Post post) : TextEnvelope(
    new AsText(() =>
        post.Contents.Select(content => $"{content.Kind}")
            .FirstOrDefault($"{post.Kind}")
    )
);
