namespace Scrivener.Core.Project;

public sealed record IntegrityProblem(ProblemSeverity Severity, string Message);