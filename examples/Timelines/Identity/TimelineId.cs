using Apia.Identity;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>A timeline is stored under its own id.</summary>
public sealed class TimelineId() : IdentityEnvelope<Timeline>(
    new AsIdentity<Timeline>(entity => entity.TimelineId)
);
