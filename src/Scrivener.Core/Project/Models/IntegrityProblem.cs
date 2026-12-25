namespace Scrivener.Core.Project.Models;

public sealed record IntegrityProblem(ProblemSeverity Severity, string Message);