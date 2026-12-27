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
        foreach (var post in new[] { Guid.NewGuid(), Guid.NewGuid() })
            conditions.Compiled(comment => comment.PostId == post);

        Assert.Single(shapes);
    }

    [Fact]
    public void Compiled_AnswersAlike_OnceTheShapeHasTestedEnoughToCompile()
    {
        var posts = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        Assert.Equal(
            2500,
            Enumerable.Range(0, 5000)
                .Select(index =>
                    new Comment(
                        Guid.NewGuid(),
                        index % 2 == 0 ? posts[1] : Guid.NewGuid(),
                        Guid.NewGuid(),
                        "text",
                        DateTime.UnixEpoch
                    )
                ).ToList()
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
            conditions.Compiled(comment => comment.PostId == secondPost)(new Comment(Guid.NewGuid(), secondPost, Guid.NewGuid(), "text", DateTime.UnixEpoch))
        );
    }

    [Fact]
    public void Compiled_AnswersByItsOwnMember_AfterAConditionOfAnotherMember()
    {
        var conditions = new ShapeRememberingConditions<Comment>();
        var post = Guid.NewGuid();
        conditions.Compiled(comment => comment.PostId == post);

        Assert.False(
            conditions.Compiled(comment => comment.AuthorId == post)(new Comment(Guid.NewGuid(), post, Guid.NewGuid(), "text", DateTime.UnixEpoch))
        );
    }

    [Fact]
    public void Compiled_FindsTheValue_WhenAnArrayOfValuesHoldsIt()
    {
        var posts = new[] { Guid.NewGuid(), Guid.NewGuid() };

        Assert.True(
            new ShapeRememberingConditions<Comment>()
                .Compiled(comment => posts.Contains(comment.PostId))(new Comment(Guid.NewGuid(), posts[1], Guid.NewGuid(), "text", DateTime.UnixEpoch))
        );
    }

    [Fact]
    public void Compiled_FindsTheValue_WhenAListOfValuesHoldsIt()
    {
        var posts = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        Assert.True(
            new ShapeRememberingConditions<Comment>()
                .Compiled(comment => posts.Contains(comment.PostId))(new Comment(Guid.NewGuid(), posts[1], Guid.NewGuid(), "text", DateTime.UnixEpoch))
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
            conditions.Compiled(written => written.PostId == post && written.AuthorId == author)(new Comment(Guid.NewGuid(), post, author, "text", DateTime.UnixEpoch))
        );
    }

    [Fact]
    public void Compiled_FindsWhatIsMissing_AfterAConditionWithAValue()
    {
        var conditions = new ShapeRememberingConditions<Booking>();
        conditions.Compiled(
            new IsOfGuest(Guid.NewGuid())
                .Statement()
        );

        Assert.True(
            conditions.Compiled(
                new IsOfGuest()
                    .Statement()
            )(new Booking(Guid.NewGuid()))
        );
    }

    [Fact]
    public void Compiled_FindsTheValue_AfterAConditionWithoutOne()
    {
        var conditions = new ShapeRememberingConditions<Booking>();
        var guest = Guid.NewGuid();
        conditions.Compiled(
            new IsOfGuest()
                .Statement()
        );

        Assert.True(
            conditions.Compiled(
                new IsOfGuest(guest)
                    .Statement()
            )(new Booking(Guid.NewGuid()) { GuestId = guest })
        );
    }

    [Fact]
    public void Compiled_Throws_WhereTheCollectionToSearchInIsMissing() =>
        Assert.Throws<ArgumentNullException>(() =>
            new ShapeRememberingConditions<Booking>()
                .Compiled(
                    Expression.Lambda<Func<Booking, bool>>(
                        Expression.Call(
                            Expression.Constant(default(List<Guid>), typeof(List<Guid>)),
                            nameof(List<Guid>.Contains),
                            [],
                            Expression.Constant(Guid.NewGuid())
                        ),
                        Expression.Parameter(typeof(Booking), "booking")
                    )
                )
        );
}
