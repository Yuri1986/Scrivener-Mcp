using System.Text.RegularExpressions;

namespace Scrivener.Wiki.Dialects.Models;

/// <summary>A link found in the content and the place it was found at.</summary>
public sealed record LinkMatch(Match Match, WikiLink Link);