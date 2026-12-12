using Apia.Test.Shared.Backends;
using ResourcePlanning.Backend;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Fresh memories of a department on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamDepartmentMemory(),
        directory => new FileDepartmentMemory(directory),
        (connection, schema) => new PostgresDepartmentMemory(connection, schema)
    );
