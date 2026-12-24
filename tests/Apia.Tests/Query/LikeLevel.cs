namespace Apia.Tests.Query;

/// <summary>A level of likes, which equals another one of the same full tens.</summary>
// It stands for a result an app writes with an equality of its own.
#pragma warning disable STRICT1003, STRICT1009
public sealed record LikeLevel(int Likes)
#pragma warning restore STRICT1003, STRICT1009
{
    private const int LEVEL_LIKES = 10;

    public bool Equals(LikeLevel? other) => other is { } given && given.Likes / LEVEL_LIKES == Likes / LEVEL_LIKES;

    public override int GetHashCode() => Likes / LEVEL_LIKES;
}
