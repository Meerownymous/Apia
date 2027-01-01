using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;

namespace Apia.Tests.Planting;

/// <summary>Post of the user it belongs to.</summary>
public sealed class BelongingPost(string content)
    : BelongingEnvelope<User>(user =>
        new PlantableEntity<Post>(new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UnixEpoch))
    );
