using System.Reflection;
using Apia.File;
using Apia.Memory;
using Apia.Postgres;
using Apia.Ram;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>The published assemblies of Apia: the core and the three backends.</summary>
public sealed class ApiaAssemblies : TheoryData<Assembly>
{
    public ApiaAssemblies()
    {
        Add(typeof(IRecall).Assembly);
        Add(typeof(RamMemory).Assembly);
        Add(typeof(FileMemory).Assembly);
        Add(typeof(PostgresMemory).Assembly);
    }
}
