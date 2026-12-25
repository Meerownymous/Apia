using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Seeding;

/// <summary>A post of the user that it belongs to.</summary>
public sealed class BelongingPost(string content)
    : BelongingEnvelope<User>(user =>
        new Seed<Post>(
            new Post(Guid.NewGuid(), user.UserId, content, 0, DateTime.UnixEpoch)
        )
    );
