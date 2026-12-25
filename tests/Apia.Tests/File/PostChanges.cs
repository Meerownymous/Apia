using System.Text;
using Apia.File;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.File;

/// <summary>Changes of a commit that saves one post, stored as the given text.</summary>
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
