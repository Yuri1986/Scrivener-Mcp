using Scrivener.Core.Text.Models;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenFindingMentions;

public sealed class ForWordEndings
{
    [Fact]
    public void CoversEndingsButNotWordMiddles()
    {
        Assert.Matches(TestParts.Statistics.MentionPattern("borys", MentionOptions.None), "A talk with Borysem.");
        Assert.DoesNotMatch(TestParts.Statistics.MentionPattern("Ala", MentionOptions.None), "A tall scala.");
        Assert.DoesNotMatch(TestParts.Statistics.MentionPattern("Borys", MentionOptions.WholeWord), "Borysem");
        Assert.Equal(["One… Two!", "Three? „Four.”", "Pięć"], TestParts.Statistics.Sentences("One… Two!\nThree? „Four.”\nPięć").Chunk(2)
            .Select(c => string.Join(' ', c)));
    }
}