using Apia.Identity;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>A tag is stored under its own id.</summary>
public sealed class TagId() : IdentityEnvelope<Tag>(
    new AsIdentity<Tag>(entity => entity.TagId)
);
