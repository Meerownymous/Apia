using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// The given commit, publishing the staged writings where it is Committed and discarding them where it is Stale or
/// throws.
/// </summary>
public sealed class WritingPublishingCommit(IStagedWritings writings, ICommit inner)
    : CommitEnvelope(async stagings =>
    {
        try
        {
            var outcome = await inner.Outcome(stagings);
            await outcome.Match(_ => writings.Publish(), _ => writings.Discard());
            return outcome;
        }
        catch
        {
            await writings.Discard();
            throw;
        }
    });
