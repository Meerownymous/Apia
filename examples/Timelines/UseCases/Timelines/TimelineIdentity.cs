using Apia.Identity;

namespace Timelines.UseCases.Timelines;

/// <summary>Identity of a timeline: its TimelineId.</summary>
public sealed class TimelineIdentity() : IdentityEnvelope<Timeline>(entity => entity.TimelineId);
