using Apia.Memory.Store;
using Apia.Tests.Entities;

namespace Apia.Tests.Postgres;

/// <summary>As many fresh users as the count says, named by their numbers.</summary>
public sealed class NumberedUsers(int count)
    : ReadOnlyCollectionEnvelope<User>(() =>
        Enumerable.Range(0, count)
            .Select(number => new User(Guid.NewGuid(), $"user-{number}"))
            .ToList()
    );
