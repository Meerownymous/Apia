using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Timelines.ImagePosting;

/// <summary>Post with the details of the image it shows.</summary>
public sealed record ImagePost(Post Post, Image Image);
