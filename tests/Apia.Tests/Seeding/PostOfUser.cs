using Apia.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>A post of the user it belongs to.</summary>
public sealed class PostOfUser(string content) : IBelonging<User>
{
    public IPlantable Of(User user) =>
        new Seed<Post>(
            new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UnixEpoch)
        );
}
