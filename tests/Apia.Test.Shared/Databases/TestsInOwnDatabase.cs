using System.Reflection;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Apia.Test.Shared.Databases;

/// <summary>The given tests, run in the given database, which is created ahead of them and dropped behind them.</summary>
public sealed class TestsInOwnDatabase(ITestFramework tests, ITemporaryDatabase database)
    : LongLivedMarshalByRefObject, ITestFramework
{
    /// <summary>The tests of xUnit, in a database of their own where APIA_POSTGRES_CONNECTION names a server.</summary>
    public TestsInOwnDatabase(IMessageSink messages)
        : this(
            new XunitTestFramework(messages),
            new TemporaryPostgresDatabase("APIA_POSTGRES_CONNECTION")
        )
    {
    }

    public ISourceInformationProvider SourceInformationProvider
    {
        set => tests.SourceInformationProvider = value;
    }

    public ITestFrameworkDiscoverer GetDiscoverer(IAssemblyInfo assembly) => tests.GetDiscoverer(assembly);

    public ITestFrameworkExecutor GetExecutor(AssemblyName assembly)
    {
        database.Create();
        return tests.GetExecutor(assembly);
    }

    public void Dispose()
    {
        tests.Dispose();
        database.Drop();
    }
}
