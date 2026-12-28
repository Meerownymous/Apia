namespace Apia.Tests.Foreign;

/// <summary>Level of likes, equal to another one with the same number of full tens.</summary>
// Example: 21 and 29 likes are the same level.
// Breaks the rules on purpose: stands for a result of an app without Strictify. No model for our code.
#pragma warning disable STRICT1003, STRICT1009
public sealed record LikeLevel(int Likes)
#pragma warning restore STRICT1003, STRICT1009
{
    private const int LEVEL_LIKES = 10;

    public bool Equals(LikeLevel? other) => other is { } given && given.Likes / LEVEL_LIKES == Likes / LEVEL_LIKES;

    public override int GetHashCode() => Likes / LEVEL_LIKES;
}
