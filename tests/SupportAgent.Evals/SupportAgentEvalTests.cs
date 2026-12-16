using System.Text.Json;
using SupportAgent.Evals.Contracts;
using SupportAgent.Evals.Implementation;
using Xunit;

namespace SupportAgent.Evals;

public class SupportAgentEvalTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ISupportAgent _agent;
    private readonly IJudgeService _judge;

    public SupportAgentEvalTests()
    {
        _agent = new ReferenceSupportAgent();
        _judge = new GroundednessJudgeService();
    }

    public static IEnumerable<object[]> LoadGoldenDataset()
    {
        var datasetPath = Path.Combine(AppContext.BaseDirectory, "Datasets", "golden-dataset.json");
        if (!File.Exists(datasetPath))
        {
            throw new FileNotFoundException(
                $"No se encontró el golden dataset en '{datasetPath}'.",
                datasetPath
            );
        }

        var json = File.ReadAllText(datasetPath);
        var cases = JsonSerializer.Deserialize<List<EvalCase>>(json, JsonOptions)
            ?? throw new InvalidOperationException("El golden dataset está vacío o tiene un formato JSON inválido.");

        foreach (var testCase in cases)
        {
            yield return [testCase];
        }
    }

    [Theory]
    [MemberData(nameof(LoadGoldenDataset))]
    public async Task Agent_ShouldSelectRightTool_AndStayGrounded(EvalCase testCase)
    {
        // 1. Ejecutar el agente capturando traza de herramientas y métricas
        var result = await _agent.ExecuteAsync(testCase.UserPrompt);

        // 2. Validación determinista: trayectoria y límites
        Assert.Contains(testCase.ExpectedTool, result.CalledTools);
        Assert.True(result.ToolCallsCount <= 3, "El agente excedió el límite de pasos.");
        Assert.True(result.LatencyMs < 5000, $"Latencia alta: {result.LatencyMs}ms");

        // 3. Validación semántica: LLM-as-a-Judge
        var verdict = await _judge.EvaluateGroundednessAsync(
            prompt: testCase.UserPrompt,
            toolOutputs: result.ToolOutputs,
            agentResponse: result.FinalAnswer,
            expectedFact: testCase.ExpectedFact
        );

        Assert.True(verdict.Passed, $"Fallo de fidelidad en {testCase.Id}: {verdict.Reason}");
    }
}
