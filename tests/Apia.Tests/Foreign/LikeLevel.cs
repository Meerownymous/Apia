namespace Apia.Tests.Foreign;

/// <summary>Level of likes that equals another one with the same number of full tens.</summary>
// For example, 21 and 29 likes are the same level. This breaks the rules on purpose, because it stands for a result from an
// app without Snippers. Don't use it as a model for our code.
#pragma warning disable SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
public sealed record LikeLevel(int Likes)
#pragma warning restore SNIP1003_InterfaceRequired, SNIP1009_RecordBehaviour
{
    private const int LEVEL_LIKES = 10;

    public bool Equals(LikeLevel? other) => other is { } given && given.Likes / LEVEL_LIKES == Likes / LEVEL_LIKES;

    public override int GetHashCode() => Likes / LEVEL_LIKES;
}
