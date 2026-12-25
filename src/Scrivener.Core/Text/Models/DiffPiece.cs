namespace Scrivener.Core.Text.Models;

public readonly record struct DiffPiece(DiffKind Kind, string Text);