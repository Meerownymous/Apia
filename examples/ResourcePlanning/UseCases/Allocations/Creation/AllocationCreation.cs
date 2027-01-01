using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using OneOf;
using OneOf.Types;
using Replycate;
using ResourcePlanning.UseCases.Allocations.SharedQueries;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases.Allocations.Creation;

/// <summary>Plans an employee onto a project, unless a day would exceed their capacity.</summary>
// The scopes decide who can be planned.
public sealed class AllocationCreation(IMemorizing memorizing, IScopes scopes)
    : UseCaseEnvelope<AllocationCreation.Wish, OneOf<Success, NoSuchProject, NotInTeam, Unacceptable, Overbooked, Conflict>>(async (wish, answer) =>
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
                return await branch.Commit() is { Value: Stale }
                    ? new Conflict("The plan, the project or your team changed in the meantime. Try again.")
                    : new Success();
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
