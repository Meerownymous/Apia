namespace Comparison;

/// <summary>Posts in Postgres.</summary>
public interface IPosts
{
    /// <summary>Post with this id.</summary>
    Task<Post> Post(Guid postId);

    /// <summary>Saves a new post and tells whether it was stored.</summary>
    Task<bool> Save(Post post);

    /// <summary>Adds one like to the post, or gives false if another change got there first.</summary>
    Task<bool> Like(Guid postId);

    /// <summary>Number of posts.</summary>
    Task<int> Count();

    /// <summary>Number of posts by the author.</summary>
    Task<int> CountOf(Guid authorId);
}
