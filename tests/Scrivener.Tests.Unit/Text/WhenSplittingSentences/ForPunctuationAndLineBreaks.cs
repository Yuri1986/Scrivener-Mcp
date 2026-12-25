using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Unit.Text.WhenSplittingSentences;

public sealed class ForPunctuationAndLineBreaks
{
    [Test]
    public async Task EndsSentenceAtEllipsisMarkQuoteAndLineBreak() => await Assert.That(TestParts.Statistics.Sentences("One… Two!\nThree? „Four.”\nPięć").Chunk(2).Select(c => string.Join(' ', c))).IsEquivalentTo(["One… Two!", "Three? „Four.”", "Pięć"], CollectionOrdering.Matching);
}