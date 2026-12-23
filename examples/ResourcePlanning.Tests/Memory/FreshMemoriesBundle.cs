using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Memory;

namespace ResourcePlanning.Tests.Memory;

/// <summary>Fresh memories of a department on every backend.</summary>
public sealed class FreshMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(new DepartmentBlueprint())
    );
