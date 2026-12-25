using Apia.Memory.Branch.Questions;
using Apia.Tests.Backend;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Query;

/// <summary>Tests that two answers are equal if they show the same values.</summary>
// If one of them may hide a value, the given function decides.
public sealed class AreAnswersEqualQueryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Result_IsTheDecision_WhenTheSecondAnswerAloneMayHideAValue(bool decision) =>
        Assert.Equal(
            decision,
            await new AreAnswersEqualQuery<IEnumerable<int>>(
                [new List<int> { 1 }],
                [new PictureNumbers([1], 2)],
                () => decision
            ).Result(
                new VerifiedRamMemory()
                    .Recall()
            )
        );

    [Fact]
    public async Task Result_IsFalse_WhenNeitherAnswerHidesAValueAndOneDiffers() =>
        Assert.False(
            await new AreAnswersEqualQuery<RatedPicture>(
                [new RatedPicture(1, 4)],
                [new RatedPicture(1, 5)],
                () => true
            ).Result(
                new VerifiedRamMemory()
                    .Recall()
            )
        );
}
