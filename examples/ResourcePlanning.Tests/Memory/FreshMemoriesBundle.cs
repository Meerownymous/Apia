using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Memory;

namespace ResourcePlanning.Tests.Memory;

/// <summary>Empty memories of a department, one for each backend.</summary>
public sealed class FreshMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(new DepartmentBlueprint())
    );
