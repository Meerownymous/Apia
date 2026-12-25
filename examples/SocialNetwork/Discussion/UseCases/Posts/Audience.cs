namespace SocialNetwork.Discussion.UseCases.Posts;

/// <summary>The people who may see a post: everyone, or the followers of its author.</summary>
public enum Audience
{
    Everyone,
    Followers
}
