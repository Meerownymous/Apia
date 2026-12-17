namespace Comparison;

/// <summary>The posts in Postgres, reached in one way of working.</summary>
public interface IPosts
{
    /// <summary>The post of the id.</summary>
    Task<Post> Post(Guid postId);

    /// <summary>Saves a new post, and answers whether it is stored.</summary>
    Task<bool> Save(Post post);

    /// <summary>Reads a post and stores it with one more like; false where another change came first.</summary>
    Task<bool> Like(Guid postId);

    /// <summary>How many posts there are.</summary>
    Task<int> Count();

    /// <summary>How many posts the author has written.</summary>
    Task<int> CountOf(Guid authorId);
}
