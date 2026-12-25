using System.Text;
using Apia.File;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.File;

/// <summary>The changes of a commit that saves one post with the given bytes.</summary>
public sealed class PostChanges(string body)
    : ReadOnlyCollectionEnvelope<OneOf<EntitySave, EntityRemoval>>(() =>
        [
            new EntitySave(
                "posts",
                "Post",
                Guid.NewGuid(),
                Guid.NewGuid(),
                Encoding.UTF8.GetBytes(body)
            )
        ]
    );
