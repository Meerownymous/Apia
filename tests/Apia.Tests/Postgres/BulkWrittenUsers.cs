using Apia.Memory.Store;
using Apia.Tests.Entities;

namespace Apia.Tests.Postgres;

/// <summary>Fresh users, more than a commit saves or removes one at a time.</summary>
public sealed class BulkWrittenUsers()
    : ReadOnlyCollectionEnvelope<User>(
        new NumberedUsers(USER_COUNT)
    )
{
    private const int USER_COUNT = 200;
}
