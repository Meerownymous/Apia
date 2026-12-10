using Apia.Identity;

namespace Timelines.UseCases.Timelines;

/// <summary>The identity of a timeline: its own id.</summary>
public sealed class TimelineIdentity() : IdentityEnvelope<Timeline>(entity => entity.TimelineId);
