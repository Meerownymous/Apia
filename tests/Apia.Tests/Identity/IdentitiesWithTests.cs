using Apia.Composition;
using Apia.Identity;
using Apia.Tests.Counting;
using Apia.Tests.Entities;
using Xunit;

namespace Apia.Tests.Identity;

/// <summary>Identities extended by a hand-written one.</summary>
public sealed class IdentitiesWithTests
{
    [Fact]
    public void NoteIdMembers_NamesNoMember_WhenAHandWrittenIdentityTakesItsPlace()
    {
        var noted = new List<string>();
        new EmptyIdentities()
            .With<Post>(post => post.AuthorId)
            .With(new PostIdentity())
            .NoteIdMembers(
                new RecordedIdMembers(noted)
            );

        Assert.Empty(noted);
    }
}
