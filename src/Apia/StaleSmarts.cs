using Apia.Memory.Branch.Commit;
using Apia.Query;

namespace Apia;

/// <summary>Tells the decisions of a branch apart that went stale: <c>stale.AnswerChanged(teamsByManagerQuery)</c>.</summary>
public static class StaleSmarts
{
    /// <summary>Whether the answer to this query changed, or to one that prints as it does.</summary>
    public static bool AnswerChanged<T>(this Stale stale, IAggregateQuery<T> query) =>
        stale.Answers.Contains(
            new ChangedAnswer($"{query}")
        );

    /// <summary>Whether the answer to this query changed, or to one that prints as it does.</summary>
    public static bool AnswerChanged<T>(this Stale stale, IProjectionQuery<T> query) =>
        stale.Answers.Contains(
            new ChangedAnswer($"{query}")
        );
}
