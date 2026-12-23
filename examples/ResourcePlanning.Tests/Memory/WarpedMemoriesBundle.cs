using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Memory;
using ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.Memory;

/// <summary>Fresh memories of a department on every backend, whose warp answers peak loads of seventy percent.</summary>
public sealed class WarpedMemoriesBundle()
    : EnumerableEnvelope<object[]>(
        new FreshMemoriesPerBackend(
            new EmptyWarps()
                .With(
                    new GivenPeakLoadsWarp(WARPED_PEAK_LOAD_PERCENT)
                ),
            new DepartmentBlueprint()
        )
    )
{
    private const int WARPED_PEAK_LOAD_PERCENT = 70;
}
