using Xunit;

namespace Apia.Tests.Storages;

/// <summary>Every storage that a browser can reach.</summary>
public sealed class StorageBundle : TheoryData<IStorage>
{
    public StorageBundle()
    {
        Add(new S3Storage());
        Add(new AzureStorage());
    }
}
