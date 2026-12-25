namespace Scrivener.Core.Text.Models;

internal readonly record struct DiffPiece(DiffKind Kind, string Text);