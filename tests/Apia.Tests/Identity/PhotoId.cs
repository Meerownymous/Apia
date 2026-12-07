using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class PhotoId : IIdentity<Photo>
{
    public Guid Of(Photo entity) => entity.MediumId;
}
