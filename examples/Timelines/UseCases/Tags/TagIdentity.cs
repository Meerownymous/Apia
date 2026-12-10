using Apia.Identity;

namespace Timelines.UseCases.Tags;

/// <summary>The identity of a tag: its own id.</summary>
public sealed class TagIdentity() : IdentityEnvelope<Tag>(entity => entity.TagId);
