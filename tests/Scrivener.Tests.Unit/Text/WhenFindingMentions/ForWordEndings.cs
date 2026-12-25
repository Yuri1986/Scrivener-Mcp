using Scrivener.Core.Text.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenFindingMentions;

public sealed class ForWordEndings
{
    [Test]
    public async Task MatchesInflectedFormWhateverTheCase() =>
        await Assert.That("A talk with Borysem.").Matches(TestParts.Statistics.MentionPattern("borys", MentionOptions.None));

    [Test]
    public async Task DoesNotMatchInsideAnotherWord() =>
        await Assert.That("A tall scala.").DoesNotMatch(TestParts.Statistics.MentionPattern("Ala", MentionOptions.None));

    [Test]
    public async Task WholeWord_DoesNotMatchInflectedForm() =>
        await Assert.That("Borysem").DoesNotMatch(TestParts.Statistics.MentionPattern("Borys", MentionOptions.WholeWord));
}