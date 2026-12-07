using Timelines.Entities;

namespace Timelines.Web.Requests;

/// <summary>What a visitor sends to remember something in a timeline.</summary>
public sealed record NewPost(PostKind Kind, string Content);
