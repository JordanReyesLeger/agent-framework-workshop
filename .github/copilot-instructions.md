# 🧪 Microsoft Agent Framework Workshop — Guía para GitHub Copilot

Repositorio oficial del taller práctico de **Microsoft Agent Framework** en **C# (.NET 9)** y **Python**, conectado a **Microsoft Foundry** con modelos de razonamiento (serie `gpt-5.4` sobre la **Responses API**).

El protagonista del repositorio es el proyecto de pruebas xUnit en C# (**`01-AgentFramework-CSharp/`**), acompañado por su espejo exacto 1:1 en Jupyter Notebooks de Python (**`01-AgentFramework-Python/`**). Ambos recorren **19 módulos progresivos (`00` → `18`)** desde la creación básica de un agente hasta orquestaciones multi-agente, workflows determinísticos y agentes gestionados en Microsoft Foundry.

---

## 🗂️ Estructura del repositorio

| Ruta | Qué contiene |
| --- | --- |
| `01-AgentFramework-CSharp/AgentFrameworkWorkshop.sln` | Solución .NET 9 dentro de la carpeta de C# |
| `01-AgentFramework-CSharp/` | **Taller principal en C# (.NET 9 + xUnit)** · 19 módulos (`00`→`18`) y 70 pruebas ejecutables |
| `01-AgentFramework-CSharp/Helpers/TestConfiguration.cs` | Fábrica central de clientes (`IChatClient`, `ReasoningChatClient`, `AIProjectClient`), provisión gobernada en Foundry (`EnsureFoundryAgent`), consumo sin recrear (`GetExistingFoundryAgent`) y agentes locales (`AIAgent`) |
| `01-AgentFramework-CSharp/Tests/` | Las 19 clases de pruebas (`00_BasicAgentCreation.cs` … `18_AgentsInWorkflows.cs`) |
| `01-AgentFramework-CSharp/WORKSHOP.md` | Guía de referencia rápida de los 19 módulos en C# |
| `01-AgentFramework-Python/` | **Espejo 1:1 en Python** · 19 Jupyter Notebooks (`notebooks/00_*.ipynb` … `18_*.ipynb`) |
| `01-AgentFramework-Python/helpers/config.py` | Equivalente en Python de `TestConfiguration.cs` (`create_chat_client()`, `create_foundry_client()`) |
| `docs/PROVIDERS_Y_RAZONAMIENTO.md` | Guía técnica a fondo sobre Providers, Responses API vs Chat Completions y Razonamiento |

---

## 🧠 Reglas de arquitectura y convenciones en C# (`01-AgentFramework-CSharp/`)

### 1. Todo agente es un `AIAgent` creado vía `TestConfiguration`

En C#, todos los módulos (excepto el Módulo 18 de Foundry directo/versionado) crean sus agentes e instancias de `IChatClient` a través de `TestConfiguration` (`Helpers/TestConfiguration.cs`):

```csharp
// Forma directa para la mayoría de pruebas
AIAgent agent = TestConfiguration.CreateAgent(
    instructions: "Eres un asistente útil. Responde en una oración.",
    name: "MiAgente",
    description: "Agente de ejemplo",
    tools: [miTool]);

// Forma con opciones avanzadas (AIContextProviders, ChatHistoryProvider, ChatOptions)
AIAgent agent = TestConfiguration.CreateAgent(
    new ChatClientAgentOptions
    {
        Name = "MiAgente",
        Description = "...",
        ChatHistoryProvider = historyProvider,
        AIContextProviders = [ new MiContextProvider() ]
    },
    storedOutputEnabled: false); // false cuando se prueba historial/compactación local
```

### 2. Responses API + Razonamiento (`ReasoningChatClient`) por defecto

| Método en `TestConfiguration` | API subyacente | Cuándo usarlo |
| --- | --- | --- |
| `CreateChatClient()` | **Responses API + `ReasoningChatClient`** (default) | Default para todos los agentes (`UseResponsesApi = true`) |
| `CreateReasoningChatClient()` | Responses API + `ReasoningChatClient` | Cuando quieres fijar explícitamente `ResponseReasoningEffortLevel` o `ResponseReasoningSummaryVerbosity` |
| `CreateChatCompletionsClient()` | Chat Completions clásico | Solo si necesitas probar un escenario específico sin Responses API |
| `CreateFoundryProjectClient()` | `AIProjectClient` (`Azure.AI.Projects`) | Cliente del proyecto de Microsoft Foundry |
| `EnsureFoundryAgent(...)` | **Microsoft Foundry Agent Service** (`CreateAgentVersion` idempotente + `ReasoningOptions`) | **Paso 1 de Gobernanza:** crea/asegura un agente versionado con razonamiento (`gpt-5.4`) en el catálogo de Foundry dentro del mismo laboratorio (reutiliza la versión si ya existe) |
| `GetExistingFoundryAgent(...)` | **Microsoft Foundry Agent Service** (`admin.GetAgent` → `AsAIAgent`) | **Paso 2 de Gobernanza:** manda a llamar un agente YA existente en Foundry Agent Service **sin volverlo a crear** (usado en Módulo 18 y en todas las orquestaciones 09→12 y 16→17) |

**Orden pedagógico de los 5 bloques del taller:**
1. **Bloque 1 (Módulos 00 → 05):** Fundamentos del Agente
2. **Bloque 2 (Módulos 06 → 08):** Memoria, Compactación, Contexto y Middleware
3. **Bloque 3 (Módulo 09):** **Introducción a Microsoft Foundry Agent Service y Gobernanza de IA** (crear agente en el laboratorio y ejemplos sencillos de cómo mandarlo a llamar sin recrearlo)
4. **Bloque 4 (Módulos 10 → 13):** **Orquestaciones Multi-Agente utilizando los agentes gobernados de Foundry Agent Service** (`Sequential`, `Concurrent`, `Handoff`, `Group Chat`)
5. **Bloque 5 (Módulos 14 → 18):** Workflows determinísticos (`14`→`16`) y grafos de agentes con Foundry (`17`→`18`)

**Detalles críticos sobre modelos de razonamiento (`gpt-5.4`):**
- **El resumen de razonamiento (`TextReasoningContent`) solo se expone por la Responses API**, nunca por Chat Completions en modelos OpenAI/GPT-5.
- **`Temperature` vs `ReasoningEffort`:** En la Responses API con modelos de la serie `gpt-5.x`, enviar `temperature` cuando `reasoning.effort != "none"` produce un error `HTTP 400`. `ReasoningChatClient` detecta automáticamente si `ChatOptions.Temperature` tiene valor y cambia `ReasoningEffortLevel` a `None` en esa llamada para evitar el fallo.
- **`StoredOutputEnabled = false` para compactación e historial local (Módulo 06):** Por defecto, la Responses API almacena el estado en el servidor (`store = true`, `previous_response_id`). Cuando se prueba `InMemoryChatHistoryProvider` o estrategias de compactación (`SlidingWindowCompactionStrategy`, `SummarizationCompactionStrategy`, `PipelineCompactionStrategy`), **debes pasar `storedOutputEnabled: false`** en `TestConfiguration.CreateAgent(options, storedOutputEnabled: false)` para que el historial viva 100 % en memoria local y la compactación surta efecto real.

### 3. Mapa de los 19 módulos (Paridad C# ↔ Python)

Cuando el usuario pida agregar, modificar o explicar un ejercicio, mantén siempre la numeración y paridad entre ambos lenguajes:

| Módulo | Archivo C# (`01-AgentFramework-CSharp/Tests/`) | Notebook Python (`01-AgentFramework-Python/notebooks/`) | API clave en C# |
| --- | --- | --- | --- |
| **00** | `00_BasicAgentCreation.cs` | `00_basic_agent_creation.ipynb` | `TestConfiguration.CreateAgent(...)`, `IChatClient.AsAIAgent(...)` |
| **01** | `01_RunningAgents.cs` | `01_running_agents.ipynb` | `agent.RunAsync(...)`, `agent.RunStreamingAsync(...)`, `TextReasoningContent`, `ChatClientAgentRunOptions` |
| **02** | `02_StructuredOutput.cs` | `02_structured_output.ipynb` | `agent.RunAsync<T>(prompt, session)` → `response.Result` |
| **03** | `03_FunctionTools.cs` | `03_function_tools.ipynb` | `AIFunctionFactory.Create(method)` + `[Description]` |
| **04** | `04_ToolApproval.cs` | `04_tool_approval.ipynb` | `ApprovalRequiredAIFunction`, `ToolApprovalRequestContent`, `req.CreateResponse(approved: true)` |
| **05** | `05_Multimodal.cs` | `05_multimodal.ipynb` | `ChatMessage(ChatRole.User, [TextContent, UriContent / DataContent])` |
| **06** | `06_ConversationsSessions.cs` | `06_conversations_sessions.ipynb` | `AgentSession`, `StateBag`, `InMemoryChatHistoryProvider`, `SerializeSessionAsync`, `SlidingWindowCompactionStrategy`, `SummarizationCompactionStrategy`, `PipelineCompactionStrategy` |
| **07** | `07_ContextProviders.cs` | `07_context_providers.ipynb` | Subclase de `AIContextProvider` (`ProvideAIContextAsync`), `ChatClientAgentOptions.AIContextProviders` |
| **08** | `08_AgentPipelineMiddleware.cs` | `08_agent_pipeline_middleware.ipynb` | `agent.AsBuilder().Use((messages, session, options, next, ct) => ...).Build()` |
| **09** | `09_FoundryAgents.cs` | `09_foundry_agents.ipynb` | `AIProjectClient.AsAIAgent(model, ...)`, `FoundryAITool`, `EnsureFoundryAgent`, `GetExistingFoundryAgent`, `FoundryAgent` |
| **10** | `10_OrchestrationSequential.cs` | `10_orchestration_sequential.ipynb` | `AgentWorkflowBuilder.BuildSequential(...)`, `ForwardIncomingMessages = false`, `RequestInfoEvent` (con `FoundryAgent`) |
| **11** | `11_OrchestrationConcurrent.cs` | `11_orchestration_concurrent.ipynb` | `AgentWorkflowBuilder.BuildConcurrent(agents, aggregator)` (con `FoundryAgent`) |
| **12** | `12_OrchestrationHandoff.cs` | `12_orchestration_handoff.ipynb` | `AgentWorkflowBuilder.CreateHandoffBuilderWith(triage).WithHandoffs(...)` (con `FoundryAgent`) |
| **13** | `13_OrchestrationGroupChat.cs` | `13_orchestration_groupchat.ipynb` | `AgentWorkflowBuilder.CreateGroupChatBuilderWith(...)`, `RoundRobinGroupChatManager`, subclases de `GroupChatManager` (con `FoundryAgent`) |
| **14** | `14_WorkflowsExecutors.cs` | `14_workflows_executors.ipynb` | `Executor<TIn, TOut>`, `[YieldsOutput]`, `WorkflowBuilder`, `QueueStateUpdateAsync` / `ReadStateAsync` |
| **15** | `15_WorkflowsEdges.cs` | `15_workflows_edges.ipynb` | `AddEdge<T>(condition:)`, `AddSwitch` (`SwitchBuilder`), `AddFanOutEdge<T>(targetSelector:)` |
| **16** | `16_WorkflowsEvents.cs` | `16_workflows_events.ipynb` | `ExecutorCompletedEvent`, `WorkflowOutputEvent`, `[SendsMessage]` loop convergente |
| **17** | `17_MultipleAgents.cs` | `17_multiple_agents.ipynb` | Coordinación manual secuencial y paralela con `Task.WhenAll` (con `FoundryAgent`) |
| **18** | `18_AgentsInWorkflows.cs` | `18_agents_in_workflows.ipynb` | `agent.BindAsExecutor(AIAgentHostOptions)` + `WorkflowBuilder.AddEdge` (con `FoundryAgent`) |

---

## ⚠️ Gotchas importantes de `Microsoft.Agents.AI` 1.5.0 y `Workflows` 1.1.0

1. **`AgentResponseUpdateEvent` y `AgentResponseEvent` heredan de `WorkflowOutputEvent`:**
   - Al consumir `await foreach (WorkflowEvent evt in run.WatchStreamAsync())`, **siempre** evalúa primero `if (evt is AgentResponseUpdateEvent updateEvt)` **sin filtros adicionales en el `if`** (pon el `if (!string.IsNullOrEmpty(updateEvt.Update?.Text))` *dentro* del bloque).
   - Si pones `if (evt is AgentResponseUpdateEvent u && !string.IsNullOrEmpty(u.Update?.Text))` seguido de `else if (evt is WorkflowOutputEvent) break;`, el primer chunk de razonamiento (`TextReasoningContent`, cuyo `.Text` es vacío) caerá en `else if (evt is WorkflowOutputEvent)` y cortará el stream prematuramente.
2. **`TurnToken(emitEvents: true)` es obligatorio en workflows de agentes:**
   - Tras iniciar un workflow de agentes con `await InProcessExecution.RunStreamingAsync(workflow, input)`, debes enviar `await run.TrySendMessageAsync(new TurnToken(emitEvents: true));` para que los agentes procesen la entrada y emitan eventos de streaming.
3. **Diagnósticos experimentales suprimidos en `.csproj`:**
   - Las APIs de compactación (`MAAI001`), handoff (`MAAIW001`), responses (`OPENAI001`) y extensions (`MEAI001`) están marcadas como `[Experimental]` en el SDK. Ya están incluidas en `<NoWarn>` dentro de `01-AgentFramework-CSharp.csproj`.
4. **Autenticación y RBAC en Microsoft Foundry:**
   - El rol ARM `Owner` sobre la suscripción **no incluye permisos de plano de datos (`dataActions`)** para invocar modelos ni crear agentes en Foundry. El usuario necesita:
     - `Cognitive Services OpenAI User`
     - `Cognitive Services User`
     - `Azure AI Developer`
   - Nunca guardes llaves ni endpoints privados en `appsettings.json` (usa `appsettings.Development.json` o `.env`, que están en `.gitignore`). Tras editar `appsettings.Development.json`, ejecuta `dotnet build` o `dotnet test` sin `--no-build` para que se copie a `bin/`.

---

## 🛠️ Comandos habituales de validación

```powershell
# Compilar la solución sin advertencias ni errores
dotnet build AgentFrameworkWorkshop.sln

# Ejecutar las 69 pruebas completas (Módulos 00 a 18)
dotnet test AgentFrameworkWorkshop.sln

# Ejecutar un módulo específico por número (ej. Módulo 09 — Sequential Orchestration)
dotnet test --filter "FullyQualifiedName~_09_" --logger "console;verbosity=detailed"

# Ejecutar solo los módulos determinísticos que NO requieren Azure OpenAI (Módulos 13, 14 y 15)
dotnet test --filter "FullyQualifiedName~_13_|FullyQualifiedName~_14_|FullyQualifiedName~_15_"
```

## 🎨 Estilo de código y documentación

- **Idioma:** Todo el código didáctico, comentarios XML, nombres de variables de dominio, `ITestOutputHelper` logs, prompts de agentes y documentación deben estar en **español claro y didáctico**.
- **Pruebas auto-contenidas:** Cada método `[Fact]` debe poderse leer de arriba a abajo como una lección independiente y escribir su resultado con `_output.WriteLine(...)`.
