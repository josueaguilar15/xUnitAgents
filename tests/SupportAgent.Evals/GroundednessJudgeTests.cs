using SupportAgent.Evals.Contracts;
using SupportAgent.Evals.Implementation;
using Xunit;

namespace SupportAgent.Evals;

public class GroundednessJudgeTests
{
    private readonly IJudgeService _judge = new GroundednessJudgeService();

    [Fact]
    public async Task Judge_ShouldFail_WhenAgentHallucinatesNumbersNotInToolOutput()
    {
        var toolOutputs = new List<ToolOutput>
        {
            new("GetRefundPolicy", "default", "Plazo máximo de devolución: 30 días calendario desde la entrega; Reembolso en 5 días hábiles")
        };

        var verdict = await _judge.EvaluateGroundednessAsync(
            prompt: "¿Cuál es la política de reembolso?",
            toolOutputs: toolOutputs,
            agentResponse: "Tienes 30 días calendario, reembolso en 5 días hábiles y además un bono de $99 USD.",
            expectedFact: "30 días calendario y reembolso en 5 días hábiles"
        );

        Assert.False(verdict.Passed);
        Assert.Contains("alucinación", verdict.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Judge_ShouldFail_WhenAgentOmitsExpectedFact()
    {
        var toolOutputs = new List<ToolOutput>
        {
            new("GetOrderStatus", "ORD-1042", "Pedido ORD-1042 | Estado: En tránsito | Entrega estimada: 18 de diciembre de 2026")
        };

        var verdict = await _judge.EvaluateGroundednessAsync(
            prompt: "¿Cómo va mi pedido ORD-1042?",
            toolOutputs: toolOutputs,
            agentResponse: "Tu pedido ORD-1042 está registrado en nuestro sistema.",
            expectedFact: "En tránsito con entrega estimada el 18 de diciembre de 2026"
        );

        Assert.False(verdict.Passed);
        Assert.Contains("omitió", verdict.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Judge_ShouldFail_WhenNoToolOutputsWereProduced()
    {
        var verdict = await _judge.EvaluateGroundednessAsync(
            prompt: "¿Cuál es el estado del pedido ORD-1042?",
            toolOutputs: [],
            agentResponse: "Tu pedido ORD-1042 está en tránsito.",
            expectedFact: "En tránsito"
        );

        Assert.False(verdict.Passed);
        Assert.Contains("salidas de herramientas", verdict.Reason, StringComparison.OrdinalIgnoreCase);
    }
}
