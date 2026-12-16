using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SupportAgent.Evals.Contracts;

namespace SupportAgent.Evals.Implementation;

/// <summary>
/// Juez determinista de fidelidad (groundedness) para evaluar la respuesta del agente.
/// Verifica que la respuesta final esté respaldada por las salidas de herramientas,
/// cubra el hecho esperado y no introduzca valores numéricos o identificadores alucinados.
/// </summary>
public sealed partial class GroundednessJudgeService : IJudgeService
{
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "de", "la", "el", "en", "y", "a", "los", "las", "del", "un", "una", "con", "por",
        "para", "al", "se", "su", "es", "que", "como", "the", "of", "in", "to", "and", "is"
    };

    public Task<JudgeVerdict> EvaluateGroundednessAsync(
        string prompt,
        IReadOnlyList<ToolOutput> toolOutputs,
        string agentResponse,
        string expectedFact,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (toolOutputs.Count == 0)
        {
            return Task.FromResult(new JudgeVerdict(
                Passed: false,
                Reason: "No existen salidas de herramientas para respaldar la respuesta del agente.",
                Score: 0.0
            ));
        }

        if (string.IsNullOrWhiteSpace(agentResponse))
        {
            return Task.FromResult(new JudgeVerdict(
                Passed: false,
                Reason: "La respuesta final del agente está vacía.",
                Score: 0.0
            ));
        }

        var combinedToolEvidence = NormalizeText(string.Join(" ", toolOutputs.Select(t => t.Content)));
        var normalizedResponse = NormalizeText(agentResponse);
        var normalizedPrompt = NormalizeText(prompt);

        var factTokens = ExtractSignificantTokens(expectedFact);
        if (factTokens.Count == 0)
        {
            return Task.FromResult(new JudgeVerdict(
                Passed: false,
                Reason: "El hecho esperado (expectedFact) no contiene términos verificables.",
                Score: 0.0
            ));
        }

        // 1. Verificar que el hecho esperado esté respaldado en la salida real de herramientas.
        var missingFromTools = factTokens.Where(token => !combinedToolEvidence.Contains(token, StringComparison.Ordinal)).ToList();
        if (missingFromTools.Count > 0)
        {
            return Task.FromResult(new JudgeVerdict(
                Passed: false,
                Reason: $"La salida de las herramientas no respalda completamente el hecho esperado. Faltan: {string.Join(", ", missingFromTools)}.",
                Score: ComputeCoverageScore(factTokens.Count, missingFromTools.Count)
            ));
        }

        // 2. Verificar que la respuesta del agente refleje el hecho esperado.
        var missingFromAnswer = factTokens.Where(token => !normalizedResponse.Contains(token, StringComparison.Ordinal)).ToList();
        if (missingFromAnswer.Count > 0)
        {
            return Task.FromResult(new JudgeVerdict(
                Passed: false,
                Reason: $"La respuesta del agente omitió partes del hecho esperado: {string.Join(", ", missingFromAnswer)}.",
                Score: ComputeCoverageScore(factTokens.Count, missingFromAnswer.Count)
            ));
        }

        // 3. Detectar posibles alucinaciones de cifras, montos o identificadores no presentes en evidencia ni prompt.
        var groundedContext = $"{combinedToolEvidence} {normalizedPrompt}";
        var responseEntities = ExtractNumericAndCodeTokens(normalizedResponse);
        var hallucinatedEntities = responseEntities
            .Where(entity => !groundedContext.Contains(entity, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (hallucinatedEntities.Count > 0)
        {
            return Task.FromResult(new JudgeVerdict(
                Passed: false,
                Reason: $"Posible alucinación detectada: la respuesta incluye datos no presentes en las herramientas ({string.Join(", ", hallucinatedEntities)}).",
                Score: 0.25
            ));
        }

        return Task.FromResult(new JudgeVerdict(
            Passed: true,
            Reason: "La respuesta es fiel a las salidas de herramientas y cubre el hecho esperado sin alucinaciones.",
            Score: 1.0
        ));
    }

    private static double ComputeCoverageScore(int totalTokens, int missingCount) =>
        Math.Round(Math.Max(0.0, (double)(totalTokens - missingCount) / totalTokens), 2);

    private static List<string> ExtractSignificantTokens(string text)
    {
        var normalized = NormalizeText(text);
        return TokenRegex()
            .Matches(normalized)
            .Select(m => m.Value)
            .Where(token => token.Length >= 2 && !StopWords.Contains(token))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static List<string> ExtractNumericAndCodeTokens(string normalizedText)
    {
        return NumericOrCodeRegex()
            .Matches(normalizedText)
            .Select(m => m.Value)
            .ToList();
    }

    private static string NormalizeText(string input)
    {
        var decomposed = input.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    [GeneratedRegex(@"[a-z0-9\-\$]+(?:\.[0-9]+)?", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"\b(?:ord|inv|tkt)-\d+\b|\$\d+(?:\.\d+)?|\b\d+(?:\.\d+)?\b", RegexOptions.Compiled)]
    private static partial Regex NumericOrCodeRegex();
}
