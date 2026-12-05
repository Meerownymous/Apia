using Apia.Identity;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>A tag is stored under its own id.</summary>
public sealed class TagId : IIdentity<Tag>
{
    public Guid Of(Tag entity) => entity.TagId;
}
