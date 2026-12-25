using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Text.WhenSplittingSentences;

public sealed class ForPunctuationAndLineBreaks
{
    [Fact]
    public void EndsSentenceAtEllipsisMarkQuoteAndLineBreak() => Assert.Equal(
        ["One… Two!", "Three? „Four.”", "Pięć"],
        TestParts.Statistics.Sentences("One… Two!\nThree? „Four.”\nPięć").Chunk(2).Select(c => string.Join(' ', c)));
}