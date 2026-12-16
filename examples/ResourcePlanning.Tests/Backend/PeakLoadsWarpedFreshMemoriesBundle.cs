using Apia.Query;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Backend;
using ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Fresh memories of a department on every backend, whose warp answers peak loads of seventy percent.</summary>
public sealed class PeakLoadsWarpedFreshMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () => new RamDepartmentMemory(PeakLoadsWarps()),
        directory => new FileDepartmentMemory(directory, PeakLoadsWarps()),
        (connection, schema) => new PostgresDepartmentMemory(connection, schema, PeakLoadsWarps())
    )
{
    private const int WARPED_PEAK_LOAD_PERCENT = 70;

    /// <summary>Warps with one warp of the peak loads, which gives seventy percent.</summary>
    private static IWarps PeakLoadsWarps() =>
        new EmptyWarps()
            .With(
                new GivenPeakLoadsWarp(WARPED_PEAK_LOAD_PERCENT)
            );
}
