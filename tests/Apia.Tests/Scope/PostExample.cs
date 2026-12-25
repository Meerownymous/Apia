using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;

namespace Apia.Tests.Scope;

/// <summary>Example of a post by the given author that says hello.</summary>
public sealed class PostExample(Guid authorId) : IExample<Post>
{
    public Post Entity() => new(Guid.NewGuid(), authorId, "Hello", 0, DateTime.UtcNow);
}
