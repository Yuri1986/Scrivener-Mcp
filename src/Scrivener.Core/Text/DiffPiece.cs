namespace Scrivener.Core.Text;

internal readonly record struct DiffPiece(DiffKind Kind, string Text);