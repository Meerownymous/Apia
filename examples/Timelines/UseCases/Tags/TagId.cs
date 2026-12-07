using Apia.Identity;

namespace Timelines.UseCases.Tags;

/// <summary>A tag is stored under its own id.</summary>
public sealed class TagId() : IdentityEnvelope<Tag>(entity => entity.TagId);
