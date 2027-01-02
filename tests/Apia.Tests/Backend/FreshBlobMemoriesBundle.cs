using Apia.Test.Shared.Databases;
using Apia.Tests.Storages;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories of every backend, and some that keep raw data in S3 or in Azure.</summary>
public sealed class FreshBlobMemoriesBundle : TheoryData<IMemories>
{
    public FreshBlobMemoriesBundle()
    {
        foreach (var memories in
            new FreshMemoriesBundle()
                .Concat<IMemories>(
                    [
                        new StorageMemories(new FreshRamMemories(), new S3Storage()),
                        new StorageMemories(new FreshPostgresMemories(new PostgresServer()), new AzureStorage())
                    ]
                )
        )
            Add(memories);
    }
}
