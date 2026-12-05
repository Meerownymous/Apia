using Apia.Memory.Branch.Commit;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Commit;

/// <summary>A changed answer prints the query it names.</summary>
public sealed class ChangedAnswerTests
{
    [Fact]
    public void ToString_NamesTheQueryWithItsValues()
    {
        var author = Guid.NewGuid();

        Assert.Equal(
            $"ChangedAnswer {{ Query = PostCount {{ AuthorId = {author} }} }}",
            new ChangedAnswer($"{new PostCount(author)}").ToString());
    }
}
