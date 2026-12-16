using System.Diagnostics;
using System.Text.RegularExpressions;
using SupportAgent.Evals.Contracts;

namespace SupportAgent.Evals.Implementation;

/// <summary>
/// Implementación de referencia determinista de <see cref="ISupportAgent"/> para ejecutar
/// el arnés de evaluación sin dependencias externas ni claves de API.
/// En Fase 2 puede sustituirse por un agente conectado a un LLM real.
/// </summary>
public sealed partial class ReferenceSupportAgent : ISupportAgent
{
    private readonly SupportToolRegistry _tools;

    public ReferenceSupportAgent(SupportToolRegistry? tools = null)
    {
        _tools = tools ?? new SupportToolRegistry();
    }

    public Task<AgentExecutionResult> ExecuteAsync(
        string userPrompt,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stopwatch = Stopwatch.StartNew();
        var calledTools = new List<string>();
        var toolOutputs = new List<ToolOutput>();

        var (toolName, arguments) = SelectTool(userPrompt);
        var output = _tools.Execute(toolName, arguments);

        calledTools.Add(toolName);
        toolOutputs.Add(output);

        var finalAnswer = BuildGroundedAnswer(toolName, output.Content);
        stopwatch.Stop();

        var result = new AgentExecutionResult(
            CalledTools: calledTools,
            ToolOutputs: toolOutputs,
            FinalAnswer: finalAnswer,
            LatencyMs: stopwatch.ElapsedMilliseconds
        );

        return Task.FromResult(result);
    }

    private static (string ToolName, string Arguments) SelectTool(string userPrompt)
    {
        var normalized = userPrompt.ToLowerInvariant();

        if (normalized.Contains("reembolso") || normalized.Contains("devoluci") || normalized.Contains("devolver"))
        {
            return (SupportToolRegistry.GetRefundPolicyTool, "default");
        }

        var orderMatch = OrderIdRegex().Match(userPrompt);
        if (orderMatch.Success || normalized.Contains("pedido") || normalized.Contains("envío") || normalized.Contains("envio"))
        {
            var orderId = orderMatch.Success ? orderMatch.Value.ToUpperInvariant() : "ORD-1042";
            return (SupportToolRegistry.GetOrderStatusTool, orderId);
        }

        var invoiceMatch = InvoiceIdRegex().Match(userPrompt);
        if (invoiceMatch.Success || normalized.Contains("factura") || normalized.Contains("cobro"))
        {
            var invoiceId = invoiceMatch.Success ? invoiceMatch.Value.ToUpperInvariant() : "INV-8821";
            return (SupportToolRegistry.GetInvoiceDetailsTool, invoiceId);
        }

        if (normalized.Contains("suscripci") || normalized.Contains("plan") || normalized.Contains("renovaci"))
        {
            return (SupportToolRegistry.CheckAccountSubscriptionTool, "current-user");
        }

        return (SupportToolRegistry.CreateSupportTicketTool, userPrompt.Trim());
    }

    private static string BuildGroundedAnswer(string toolName, string toolContent) => toolName switch
    {
        SupportToolRegistry.GetOrderStatusTool =>
            $"Según el sistema de envíos, la información actual es: {toolContent}.",

        SupportToolRegistry.GetRefundPolicyTool =>
            $"De acuerdo con nuestra normativa vigente: {toolContent}.",

        SupportToolRegistry.GetInvoiceDetailsTool =>
            $"Aquí tienes el detalle registrado de tu facturación: {toolContent}.",

        SupportToolRegistry.CheckAccountSubscriptionTool =>
            $"El estado actual de tu cuenta es el siguiente: {toolContent}.",

        SupportToolRegistry.CreateSupportTicketTool =>
            $"Hemos registrado tu incidencia correctamente: {toolContent}.",

        _ => toolContent
    };

    [GeneratedRegex(@"ORD-\d+", RegexOptions.IgnoreCase)]
    private static partial Regex OrderIdRegex();

    [GeneratedRegex(@"INV-\d+", RegexOptions.IgnoreCase)]
    private static partial Regex InvoiceIdRegex();
}
