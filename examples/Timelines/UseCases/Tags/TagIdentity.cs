using Apia.Identity;

namespace Timelines.UseCases.Tags;

/// <summary>Identity of a tag: its TagId.</summary>
public sealed class TagIdentity() : IdentityEnvelope<Tag>(entity => entity.TagId);
