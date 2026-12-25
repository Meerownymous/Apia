using System.Reflection;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Apia.Test.Shared.Databases;

/// <summary>A test framework that creates a database before its tests and deletes it after them.</summary>
public sealed class OwnDatabaseTestFramework(ITestFramework tests, ITemporaryDatabase database)
    : LongLivedMarshalByRefObject, ITestFramework
{
    /// <summary>The test framework of xUnit, with a new database if APIA_POSTGRES_CONNECTION names a server.</summary>
    public OwnDatabaseTestFramework(IMessageSink messages)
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
