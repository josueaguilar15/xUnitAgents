namespace SupportAgent.Evals.Contracts;

public record JudgeVerdict(
    bool Passed,
    string Reason,
    double Score = 1.0
);

public interface IJudgeService
{
    Task<JudgeVerdict> EvaluateGroundednessAsync(
        string prompt,
        IReadOnlyList<ToolOutput> toolOutputs,
        string agentResponse,
        string expectedFact,
        CancellationToken cancellationToken = default
    );
}
