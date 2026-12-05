using Apia.Identity;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>A timeline is stored under its own id.</summary>
public sealed class TimelineId : IIdentity<Timeline>
{
    public Guid Of(Timeline entity) => entity.TimelineId;
}
