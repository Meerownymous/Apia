using Apia.Query;
using Apia.Test.Shared;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Memory;
using ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.Memory;

/// <summary>
/// Empty memories of a department, one for each backend, with a warp that gives peak loads of seventy percent.
/// </summary>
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
