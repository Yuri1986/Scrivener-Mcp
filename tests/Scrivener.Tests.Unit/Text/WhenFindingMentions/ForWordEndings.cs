using Scrivener.Core.Text.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenFindingMentions;

public sealed class ForWordEndings
{
    [Fact]
    public void MatchesInflectedFormWhateverTheCase() =>
        Assert.Matches(TestParts.Statistics.MentionPattern("borys", MentionOptions.None), "A talk with Borysem.");

    [Fact]
    public void DoesNotMatchInsideAnotherWord() =>
        Assert.DoesNotMatch(TestParts.Statistics.MentionPattern("Ala", MentionOptions.None), "A tall scala.");

    [Fact]
    public void WholeWord_DoesNotMatchInflectedForm() =>
        Assert.DoesNotMatch(TestParts.Statistics.MentionPattern("Borys", MentionOptions.WholeWord), "Borysem");
}