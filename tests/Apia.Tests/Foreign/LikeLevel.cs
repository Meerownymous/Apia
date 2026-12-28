namespace Apia.Tests.Foreign;

/// <summary>Level of likes, equal to another one with the same number of full tens.</summary>
// Example: 21 and 29 likes are the same level.
// Breaks the rules on purpose: stands for a result of an app without Snippers. No model for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
public sealed record LikeLevel(int Likes)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
{
    private const int LEVEL_LIKES = 10;

    public bool Equals(LikeLevel? other) => other is { } given && given.Likes / LEVEL_LIKES == Likes / LEVEL_LIKES;

    public override int GetHashCode() => Likes / LEVEL_LIKES;
}
