using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using OneOf;
using ResourcePlanning.UseCases.Allocations.SharedQueries;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases.Allocations.Creation;

/// <summary>Plans an employee onto a project, unless a day would exceed their capacity.</summary>
// The scopes decide who can be planned.
public sealed class AllocationCreation(IMemorizing memorizing, IScopes scopes)
    : UseCaseEnvelope<AllocationCreation.Wish, OneOf<AllocationCreation.Planned, NoSuchProject, NotInTeam, Unacceptable, Overbooked, StalePlan>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Project>()
            .Entity(wish.ProjectId)
            .Match(project => true, _ => false);
        var peakPercent = await PeakPercentWithWish(branch, wish);
        var allocation = NewAllocation(wish);
        return await answer.Require(known, () => new NoSuchProject(wish.ProjectId))
            .Require(
                new EntityScope<Allocation>(scopes)
                    .CanWrite(allocation),
                () => new NotInTeam(wish.EmployeeId)
            ).Require(
                HasDays(wish) && HasValidCapacity(wish),
                () => new Unacceptable(
                    $"An allocation takes 1 to {FULL_CAPACITY_PERCENT} percent of capacity and ends "
                    + "no earlier than it begins."
                )
            ).Require(peakPercent <= FULL_CAPACITY_PERCENT, () => new Overbooked(wish.EmployeeId, peakPercent))
            .Then(async () =>
            {
                await branch.Save(allocation);
                return await branch.Commit()
                    .Match(_ => false, stale => true)
                        ? new StalePlan(wish.EmployeeId)
                        : new Planned(allocation.AllocationId);
            });
    })
{
    private const int FULL_CAPACITY_PERCENT = 100;

    /// <summary>Manager's wish to plan an employee onto a project.</summary>
    public sealed record Wish(
        Guid ManagerId,
        Guid EmployeeId,
        Guid ProjectId,
        DateOnly FirstDay,
        DateOnly LastDay,
        int CapacityPercent
    );

    /// <summary>Outcome: the employee is planned onto the project.</summary>
    public readonly record struct Planned(Guid AllocationId);

    private static bool HasDays(Wish wish) => wish.FirstDay <= wish.LastDay;

    private static bool HasValidCapacity(Wish wish) => wish.CapacityPercent is > 0 and <= FULL_CAPACITY_PERCENT;

    private static async Task<int> PeakPercentWithWish(IBranch branch, Wish wish) =>
        (
            await branch
                .Aggregate(new PeakLoadsQuery([wish.EmployeeId], wish.FirstDay, wish.LastDay))
                .SingleAsync()
        ).CapacityPercent + wish.CapacityPercent;

    private static Allocation NewAllocation(Wish wish) =>
        new(Guid.NewGuid(), wish.EmployeeId, wish.ProjectId, wish.FirstDay, wish.LastDay, wish.CapacityPercent);
}
