using Apia.Identity;

namespace Timelines.UseCases.Timelines;

/// <summary>A timeline is stored under its own id.</summary>
public sealed class TimelineIdentity() : IdentityEnvelope<Timeline>(entity => entity.TimelineId);
