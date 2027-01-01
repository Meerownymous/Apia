using Xunit;

namespace Apia.Tests.Storages;

/// <summary>Every storage for raw data outside the app.</summary>
public sealed class StorageBundle : TheoryData<IStorage>
{
    public StorageBundle()
    {
        Add(new S3Storage());
        Add(new AzureStorage());
    }
}
