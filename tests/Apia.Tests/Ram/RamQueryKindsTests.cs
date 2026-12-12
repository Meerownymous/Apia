using Apia.Ram;
using Apia.Tests.Query;
using Xunit;

namespace Apia.Tests.Ram;

/// <summary>Query kinds kept in the process.</summary>
public sealed class RamQueryKindsTests
{
    [Fact]
    public void Note_AnswersTrue_ForAKindNotNotedBefore()
    {
        Assert.True(
            new RamQueryKinds()
                .Note(
                    $"{new TimesAskedQuery([])}"
                )
        );
    }

    [Fact]
    public void Note_AnswersFalse_ForAKindNotedBefore()
    {
        var kinds = new RamQueryKinds();
        kinds.Note(
            $"{new TimesAskedQuery([])}"
        );

        Assert.False(
            kinds.Note(
                $"{new TimesAskedQuery([])}"
            )
        );
    }

    [Fact]
    public void Note_AnswersTrue_ForAnotherKind()
    {
        var kinds = new RamQueryKinds();
        kinds.Note(
            $"{new TimesAskedQuery([])}"
        );

        Assert.True(
            kinds.Note(
                $"{new TimesAskedResultsQuery([])}"
            )
        );
    }

    [Fact]
    public void Note_AnswersTrue_ForAKindForgotten()
    {
        var kinds = new RamQueryKinds();
        kinds.Note(
            $"{new TimesAskedQuery([])}"
        );
        kinds.Forget(
            $"{new TimesAskedQuery([])}"
        );

        Assert.True(
            kinds.Note(
                $"{new TimesAskedQuery([])}"
            )
        );
    }
}
