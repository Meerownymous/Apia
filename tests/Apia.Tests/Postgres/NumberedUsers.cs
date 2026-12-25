using Apia.Memory.Store;
using Apia.Tests.Entities;

namespace Apia.Tests.Postgres;

/// <summary>New users in the given number, named user-0, user-1 and so on.</summary>
public sealed class NumberedUsers(int count)
    : ReadOnlyCollectionEnvelope<User>(() =>
        Enumerable.Range(0, count)
            .Select(number => new User(Guid.NewGuid(), $"user-{number}"))
            .ToList()
    );
