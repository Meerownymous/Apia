using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class ConcertId : IIdentity<Concert>
{
    public Guid Of(Concert entity) => entity.ConcertId;
}
