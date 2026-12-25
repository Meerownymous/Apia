namespace Apia.Memory.Branch.Commit;

/// <summary>The given staged changes as one.</summary>
public sealed class JoinedStagedChanges(IReadOnlyCollection<IStagedChanges> changes)
    : StagedChangesEnvelope(
        async () =>
        {
            // All of them are asked, so the answer names everything that changed.
            var stale = new List<Changed>();
            foreach (var staged in changes)
                stale.AddRange(await staged.StaleReads());
            return stale;
        },
        () =>
            changes.SelectMany(staged => staged.Writes())
                .ToList(),
        async () =>
        {
            foreach (var staged in changes)
                await staged.Apply();
        }
    );
