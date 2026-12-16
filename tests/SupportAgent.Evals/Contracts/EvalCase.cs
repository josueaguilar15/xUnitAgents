namespace SupportAgent.Evals.Contracts;

public record EvalCase(
    string Id,
    string UserPrompt,
    string ExpectedTool,
    string ExpectedFact
);
