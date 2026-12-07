using Apia.Identity;
using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases.Timelines.Data;

/// <summary>A timeline is stored under its own id.</summary>
public sealed class TimelineId() : IdentityEnvelope<Timeline>(entity => entity.TimelineId);
