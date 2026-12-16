# xUnitAgents

Demostración de pruebas y evaluación automatizada de agentes en **.NET 10** con un único proyecto **xUnit**.

## Estructura del proyecto

```text
xUnitAgents/
├── xUnitAgents.sln
└── tests/
    └── SupportAgent.Evals/
        ├── SupportAgent.Evals.csproj
        ├── Contracts/                         # EvalCase, ISupportAgent, IJudgeService, DTOs
        ├── Implementation/                    # Herramientas, agente y juez de referencia
        ├── Datasets/                          # golden-dataset.json
        ├── SupportAgentEvalTests.cs           # Suite principal [Theory] + [MemberData]
        └── GroundednessJudgeTests.cs          # Pruebas de detección de alucinaciones y omisiones
```

## Requisitos

- .NET SDK 10.0+

## Cómo ejecutar las pruebas

```bash
dotnet test --logger "console;verbosity=normal"
```

## Qué valida `SupportAgentEvalTests`

Para cada caso definido en `tests/SupportAgent.Evals/Datasets/golden-dataset.json`:

1. **Ejecución del agente con traza**: invoca `_agent.ExecuteAsync(testCase.UserPrompt)` capturando herramientas utilizadas, conteo de pasos, latencia, salidas de herramientas y respuesta final.
2. **Validación determinista**:
   - Selección correcta de herramienta (`Assert.Contains(testCase.ExpectedTool, result.CalledTools)`).
   - Límite de pasos (`result.ToolCallsCount <= 3`).
   - Presupuesto de latencia (`result.LatencyMs < 5000`).
3. **Validación semántica (LLM-as-a-Judge)**:
   - `_judge.EvaluateGroundednessAsync(...)` verifica fidelidad (*groundedness*) respecto a `ToolOutputs` y cobertura de `ExpectedFact`.
