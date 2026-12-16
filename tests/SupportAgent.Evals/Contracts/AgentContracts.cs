namespace SupportAgent.Evals.Contracts;

public record ToolOutput(
    string ToolName,
    string Arguments,
    string Content
);

public record AgentExecutionResult(
    IReadOnlyList<string> CalledTools,
    IReadOnlyList<ToolOutput> ToolOutputs,
    string FinalAnswer,
    long LatencyMs
)
{
    public int ToolCallsCount => CalledTools.Count;
}

public interface ISupportAgent
{
    Task<AgentExecutionResult> ExecuteAsync(
        string userPrompt,
        CancellationToken cancellationToken = default
    );
}
