using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using ResourcePlanning.UseCases.Allocations.SharedQueries;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;
using ResourcePlanning.UseCases.Teams.SharedQueries;

namespace ResourcePlanning.UseCases.Allocations.Creation;

/// <summary>Plans an employee of the manager's teams onto a project, on every day within their capacity.</summary>
public sealed class AllocationCreation(IBranches branches)
    : UseCaseEnvelope<AllocationCreation.Wish, OneOf<Allocation, NoSuchProject, NotInTeam, Unacceptable, Overbooked, StalePlan>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Project>(wish.ProjectId)
            .Match(_ => true, _ => false);
        var inTeam = await IsInTeam(branch, wish);
        var acceptable = Acceptable(wish);
        var peakPercent = await PeakPercent(branch, wish);
        var allocation = NewAllocation(wish);
        return await answer.Require(known, () => new NoSuchProject(wish.ProjectId))
            .Require(inTeam, () => new NotInTeam(wish.EmployeeId))
            .Require(acceptable, () => new Unacceptable($"An allocation takes 1 to {FULL_CAPACITY_PERCENT} percent of capacity and ends no earlier than it begins."))
            .Require(peakPercent <= FULL_CAPACITY_PERCENT, () => new Overbooked(wish.EmployeeId, peakPercent))
            .Then(async () =>
            {
                await branch.Save(allocation);
                return await branch.Commit() is { Value: Stale } ? new StalePlan(wish.EmployeeId) : allocation;
            });
    })
{
    private const int FULL_CAPACITY_PERCENT = 100;

    /// <summary>A manager's wish to plan an employee onto a project from the first day through the last.</summary>
    public sealed record Wish(
        Guid ManagerId,
        Guid EmployeeId,
        Guid ProjectId,
        DateOnly FirstDay,
        DateOnly LastDay,
        int CapacityPercent
    );

    /// <summary>Whether the employee is in a team of the manager.</summary>
    private static async Task<bool> IsInTeam(IBranch branch, Wish wish) => await
        branch.Aggregate(
            new TeamsByManagerQuery(wish.ManagerId)
        )
            .AnyAsync(team => team.MemberIds.Contains(wish.EmployeeId));

    /// <summary>Whether the wish is for a day at least and for a share of the capacity.</summary>
    private static bool Acceptable(Wish wish) =>
        wish.FirstDay <= wish.LastDay && wish.CapacityPercent is > 0 and <= FULL_CAPACITY_PERCENT;

    /// <summary>What is planned on the employee's fullest day of the period, the wish added, in percent of their capacity.</summary>
    private static async Task<int> PeakPercent(IBranch branch, Wish wish)
    {
        var peakLoad = await branch
            .Aggregate(
                new PeakLoadsByEmployeesQuery([wish.EmployeeId], wish.FirstDay, wish.LastDay)
            )
            .SingleAsync();
        return peakLoad.CapacityPercent + wish.CapacityPercent;
    }

    /// <summary>The allocation the wish asks for.</summary>
    private static Allocation NewAllocation(Wish wish) =>
        new(Guid.NewGuid(), wish.EmployeeId, wish.ProjectId, wish.FirstDay, wish.LastDay, wish.CapacityPercent);
}
