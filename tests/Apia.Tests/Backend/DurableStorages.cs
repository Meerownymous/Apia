using Apia.Memory;
using Apia.Ram;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Every storage that keeps its entities beyond one memory.</summary>
public sealed class DurableStorages : TheoryData<IStorage>
{
    public DurableStorages()
    {
        foreach (var storage in ((IEnumerable<IStorage>)new Storages()).Where(storage => storage is not RamStorage))
            Add(storage);
    }
}
