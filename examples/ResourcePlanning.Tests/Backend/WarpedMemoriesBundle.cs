using Apia.File;
using Apia.Postgres;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Backends;
using ResourcePlanning.Backend;
using ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Fresh memories of a department on every backend, whose warp answers peak loads of seventy percent.</summary>
public sealed class WarpedMemoriesBundle()
    : FreshMemoriesBundleEnvelope(
        () =>
            new RamMemory(
                PeakLoadsWarps(),
                new DepartmentBlueprint()
            ),
        directory =>
            new FileMemory(
                directory,
                PeakLoadsWarps(),
                new DepartmentBlueprint()
            ),
        (connection, schema) =>
            new PostgresMemory(
                connection,
                schema,
                PeakLoadsWarps(),
                new DepartmentBlueprint()
            )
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
