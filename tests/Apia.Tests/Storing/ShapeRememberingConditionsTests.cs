using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Store;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Storing;

public sealed class ShapeRememberingConditionsTests
{
    [Fact]
    public void Compiled_KeepsOneShape_ForTwoConditionsOfTheSameShape()
    {
        var shapes = new ConcurrentDictionary<string, Shape<Comment>>();
        var conditions = new ShapeRememberingConditions<Comment>(shapes);
        conditions.Compiled(
            OnPost(Guid.NewGuid())
        );
        conditions.Compiled(
            OnPost(Guid.NewGuid())
        );

        Assert.Single(shapes);
    }

    [Fact]
    public void Compiled_AnswersAlike_OnceTheShapeHasTestedEnoughToCompile()
    {
        var posts = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        Assert.Equal(
            2500,
            Enumerable.Range(0, 5000)
                .Select(index => Commenting(index % 2 == 0 ? posts[1] : Guid.NewGuid(), Guid.NewGuid()))
                .ToList()
                .Count(
                    new ShapeRememberingConditions<Comment>()
                        .Compiled(comment => posts.Contains(comment.PostId))
                )
        );
    }

    [Fact]
    public void Compiled_AnswersWithItsOwnValue_AfterAnotherConditionOfTheSameShape()
    {
        var conditions = new ShapeRememberingConditions<Comment>();
        var firstPost = Guid.NewGuid();
        var secondPost = Guid.NewGuid();
        conditions.Compiled(comment => comment.PostId == firstPost);

        Assert.True(
            conditions.Compiled(comment => comment.PostId == secondPost)(
                Commenting(secondPost, Guid.NewGuid())
            )
        );
    }

    [Fact]
    public void Compiled_AnswersByItsOwnMember_AfterAConditionOfAnotherMember()
    {
        var conditions = new ShapeRememberingConditions<Comment>();
        var post = Guid.NewGuid();
        conditions.Compiled(comment => comment.PostId == post);

        Assert.False(
            conditions.Compiled(comment => comment.AuthorId == post)(
                Commenting(post, Guid.NewGuid())
            )
        );
    }

    [Fact]
    public void Compiled_FindsTheValue_WhenAnArrayOfValuesHoldsIt()
    {
        var posts = new[] { Guid.NewGuid(), Guid.NewGuid() };

        Assert.True(
            new ShapeRememberingConditions<Comment>()
                .Compiled(comment => posts.Contains(comment.PostId))(
                    Commenting(posts[1], Guid.NewGuid())
                )
        );
    }

    [Fact]
    public void Compiled_FindsTheValue_WhenAListOfValuesHoldsIt()
    {
        var posts = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        Assert.True(
            new ShapeRememberingConditions<Comment>()
                .Compiled(comment => posts.Contains(comment.PostId))(
                    Commenting(posts[1], Guid.NewGuid())
                )
        );
    }

    [Fact]
    public void Compiled_AnswersByEachValue_WhereOneConstantStandsInTwoPlaces()
    {
        var comment = Expression.Parameter(typeof(Comment), "comment");
        var post = Guid.NewGuid();
        var postValue = Expression.Constant(post);
        var conditions = new ShapeRememberingConditions<Comment>();
        conditions.Compiled(
            Expression.Lambda<Func<Comment, bool>>(
                Expression.AndAlso(
                    Expression.Equal(
                        Expression.Property(comment, nameof(Comment.PostId)),
                        postValue
                    ),
                    Expression.Equal(
                        Expression.Property(comment, nameof(Comment.AuthorId)),
                        postValue
                    )
                ),
                comment
            )
        );
        var author = Guid.NewGuid();

        Assert.True(
            conditions.Compiled(written => written.PostId == post && written.AuthorId == author)(
                Commenting(post, author)
            )
        );
    }

    /// <summary>The condition that a comment is on the post, the same shape for every post.</summary>
    private static Expression<Func<Comment, bool>> OnPost(Guid post) => comment => comment.PostId == post;

    /// <summary>A comment on the post by the author.</summary>
    private static Comment Commenting(Guid post, Guid author) =>
        new(Guid.NewGuid(), post, author, "text", DateTime.UnixEpoch);
}
