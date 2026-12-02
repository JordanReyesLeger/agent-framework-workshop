# 🧪 Workshop: Microsoft Agent Framework — Pruebas Unitarias (C#)

> Proyecto de demostración con pruebas unitarias xUnit que cubren las funcionalidades principales del **Microsoft Agent Framework** (`Microsoft.Agents.AI`, `Microsoft.Agents.AI.OpenAI`, `Microsoft.Agents.AI.Workflows` y `Microsoft.Agents.AI.Foundry`), alineado 1 a 1 con los **19 módulos (00→18)** del [workshop en Python](../01-AgentFramework-Python/).

## 📋 Requisitos previos

- **.NET 9.0 SDK**
- **Microsoft Foundry / Azure OpenAI** con un deployment con razonamiento (ej. `gpt-5.4`)
- Autenticación dual (funciona tanto para los modelos `00→08` como para el proyecto y agentes de Foundry `09→18`):
  - **Opción A (`ApiKey`)**: ideal para participantes del taller sin acceso RBAC a la suscripción de Azure.
  - **Opción B (`az login` / `DefaultAzureCredential`)**: deja `ApiKey` vacío si tienes permisos en la suscripción.
- Configurar `appsettings.json` / `appsettings.Development.json`:

```json
{
  "AzureOpenAI": {
    "Endpoint": "https://demofroundryse.services.ai.azure.com/",
    "EndpointProject": "https://demofroundryse.services.ai.azure.com/api/projects/ProjectSE",
    "ApiKey": "",
    "DeploymentName": "gpt-5.4",
    "UseResponsesApi": true,
    "ReasoningEffort": "low",
    "ReasoningSummary": "detailed",
    "FoundryAgentName": "mi-agente-taller"
  }
}
```

## 🚀 Ejecución

```bash
# Ejecutar todas las pruebas (Módulos 00 a 18)
dotnet test

# Ejecutar un módulo específico (ejemplo: módulo 09)
dotnet test --filter "FullyQualifiedName~_09_"

# Ejecutar una prueba específica
dotnet test --filter "Should_Use_Single_Function_Tool"

# Ver salida detallada con los logs de cada prueba
dotnet test --logger "console;verbosity=detailed"
```

---

## 🎓 Índice de los 19 Módulos (Paridad 1:1 con Python)

| # | Archivo C# | Notebook Python equivalente | Conceptos principales | ¿Requiere LLM? |
|---|------------|-----------------------------|-----------------------|----------------|
| 00 | `Tests/00_BasicAgentCreation.cs` | `00_basic_agent_creation.ipynb` | `CreateAgent`, `IChatClient.AsAIAgent()`, `RunAsync` | ✅ |
| 01 | `Tests/01_RunningAgents.cs` | `01_running_agents.ipynb` | `RunAsync`, `RunStreamingAsync` + `TextReasoningContent`, `ChatClientAgentRunOptions` | ✅ |
| 02 | `Tests/02_StructuredOutput.cs` | `02_structured_output.ipynb` | `RunAsync<T>()` con esquemas JSON tipados y objetos anidados | ✅ |
| 03 | `Tests/03_FunctionTools.cs` | `03_function_tools.ipynb` | `AIFunctionFactory.Create` + `[Description]`, lambdas y plugin `LightsPlugin` | ✅ |
| 04 | `Tests/04_ToolApproval.cs` | `04_tool_approval.ipynb` | `ApprovalRequiredAIFunction`, `ToolApprovalRequestContent` y ciclo completo HITL | ✅ |
| 05 | `Tests/05_Multimodal.cs` | `05_multimodal.ipynb` | `ChatMessage` con `UriContent` (URL) y `DataContent` (base64 inline) | ✅ |
| 06 | `Tests/06_ConversationsSessions.cs` | `06_conversations_sessions.ipynb` | `AgentSession`, `StateBag`, `InMemoryChatHistoryProvider`, serialización y compactación (`SlidingWindow`, `Summarization`, `Pipeline`) | ✅ |
| 07 | `Tests/07_ContextProviders.cs` | `07_context_providers.ipynb` | `AIContextProvider`, múltiples proveedores y estado por sesión | ✅ |
| 08 | `Tests/08_AgentPipelineMiddleware.cs` | `08_agent_pipeline_middleware.ipynb` | `agent.AsBuilder().Use(...)`, patrón cebolla y captura de metadatos | ✅ |
| **09** | `Tests/09_FoundryAgents.cs` | `09_foundry_agents.ipynb` | 🏛️ **Introducción a Foundry Agent Service:** `EnsureFoundryAgent`, `GetExistingFoundryAgent` (sin recrear), sesiones y tools | ✅ (Foundry) |
| **10** | `Tests/10_OrchestrationSequential.cs` | `10_orchestration_sequential.ipynb` | 🎼 `AgentWorkflowBuilder.BuildSequential` con agentes de Foundry Agent Service, streaming, `ForwardIncomingMessages = false` y pausa HITL | ✅ (Foundry) |
| **11** | `Tests/11_OrchestrationConcurrent.cs` | `11_orchestration_concurrent.ipynb` | 🎼 `AgentWorkflowBuilder.BuildConcurrent` con agentes de Foundry Agent Service, agregador custom + síntesis LLM y streaming paralelo | ✅ (Foundry) |
| **12** | `Tests/12_OrchestrationHandoff.cs` | `12_orchestration_handoff.ipynb` | 🎼 `AgentWorkflowBuilder.CreateHandoffBuilderWith` con agentes de Foundry Agent Service, `.WithHandoffs` restringidos y multi-turno | ✅ (Foundry) |
| **13** | `Tests/13_OrchestrationGroupChat.cs` | `13_orchestration_groupchat.ipynb` | 🎼 `CreateGroupChatBuilderWith` con agentes de Foundry Agent Service, `RoundRobinGroupChatManager`, moderador LLM y junta técnica | ✅ (Foundry) |
| 14 | `Tests/14_WorkflowsExecutors.cs` | `14_workflows_executors.ipynb` | `Executor<TIn, TOut>`, `[YieldsOutput]`, `WorkflowBuilder` y estado compartido | ❌ |
| 15 | `Tests/15_WorkflowsEdges.cs` | `15_workflows_edges.ipynb` | `AddEdge`, `AddEdge<T>(condition:)`, `AddSwitch` (`SwitchBuilder`) y `AddFanOutEdge<T>` (`targetSelector`) | ❌ |
| 16 | `Tests/16_WorkflowsEvents.cs` | `16_workflows_events.ipynb` | `ExecutorCompletedEvent`, `WorkflowOutputEvent` y loop convergente (`Guesser` ↔ `Judge`) | ❌ |
| 17 | `Tests/17_MultipleAgents.cs` | `17_multiple_agents.ipynb` | Coordinación manual de agentes de Foundry Agent Service en secuencia y en paralelo con `Task.WhenAll` | ✅ (Foundry) |
| 18 | `Tests/18_AgentsInWorkflows.cs` | `18_agents_in_workflows.ipynb` | Resumen de `AgentWorkflowBuilder` + grafo manual con `BindAsExecutor` y enrutamiento condicional con agentes de Foundry | ✅ (Foundry) |

---

## 📚 Detalle por Módulo

### Módulo 00 — Creación Básica de Agentes (`Tests/00_BasicAgentCreation.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Create_Agent_With_Custom_Options` | Crea agente con nombre, instrucciones y descripción |
| `Should_Create_Agent_And_Get_Basic_Response` | Crea agente y verifica que responde correctamente |
| `Should_Create_Agent_With_AsAIAgent_Extension` | Crea `IChatClient` compartido y lo convierte con `.AsAIAgent()` |

### Módulo 01 — Ejecución de Agentes (`Tests/01_RunningAgents.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Agent_And_Get_Complete_Response` | Ejecución completa con `RunAsync` |
| `Should_Stream_Response_Token_By_Token` | Streaming token por token con `RunStreamingAsync` y captura de `TextReasoningContent` |
| `Should_Run_Agent_With_Custom_Run_Options` | Ejecución con opciones personalizadas (`Temperature`, `MaxOutputTokens`) |

### Módulo 02 — Salida Estructurada (`Tests/02_StructuredOutput.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Return_Structured_Sentiment_Analysis` | Extrae análisis de sentimiento como objeto tipado con `RunAsync<SentimentAnalysis>` |
| `Should_Return_Structured_Nested_Object` | Extrae objetos anidados complejos (`ExtractedPersonInfo` + `AddressInfo`) |

### Módulo 03 — Herramientas de Función (`Tests/03_FunctionTools.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Use_Single_Function_Tool` | Agente usa la herramienta `GetWeather` |
| `Should_Select_Appropriate_Tool_From_Multiple` | Agente selecciona entre clima, hora y búsqueda de productos |
| `Should_Use_Inline_Lambda_Tools` | Herramientas definidas como lambdas en línea |
| `Should_Use_Lights_Plugin_Tools` | Agente controla luces inteligentes con `LightsPlugin` |

### Módulo 04 — Aprobación de Herramientas / HITL (`Tests/04_ToolApproval.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Require_Approval_Before_Sending_Email` | Intercepta `ToolApprovalRequestContent`, aprueba y completa el envío de correo |
| `Should_Mix_Normal_And_Approval_Tools` | Combina búsqueda directa (`SearchDatabase`) y eliminación con aprobación (`DeleteRecord`) |

### Módulo 05 — Multimodal (`Tests/05_Multimodal.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Analyze_Image_From_Url` | Analiza una imagen pública con `UriContent` |
| `Should_Process_Text_And_Image_Together` | Analiza una imagen PNG en base64 inline con `DataContent` |

### Módulo 06 — Conversaciones, Sesiones y Compactación (`Tests/06_ConversationsSessions.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Not_Remember_Without_Session` | Demuestra aislamiento entre sesiones distintas |
| `Should_Maintain_Conversation_Context_With_Session` | Persistencia de contexto en 3 turnos |
| `Should_Use_StateBag_For_Custom_Session_State` | Almacena metadatos personalizados en `session.StateBag` |
| `Should_Store_History_With_InMemoryChatHistoryProvider` | Inspecciona el historial almacenado con `InMemoryChatHistoryProvider` |
| `Should_Serialize_And_Deserialize_Session` | Serializa y restaura una sesión con `SerializeSessionAsync` / `DeserializeSessionAsync` |
| `Should_Compact_History_With_SlidingWindowStrategy` | Compacta historial con ventana deslizante (`SlidingWindowCompactionStrategy`) |
| `Should_Compact_History_With_SummarizationStrategy` | Resume turnos antiguos con LLM (`SummarizationCompactionStrategy`) |
| `Should_Compact_History_With_PipelineStrategy` | Pipeline compuesto (`ToolResult` → `Summarization` → `SlidingWindow`) |
| `Should_Compare_ChatCompletions_Vs_ResponsesApi_Session_State` | Compara el estado de sesión entre Chat Completions (stateless local) y Responses API (`resp_...` en servidor) |
| `Should_Compare_ChatCompletions_Vs_ResponsesApi_Reasoning_Output` | Demuestra que Responses API expone `TextReasoningContent` (`gpt-5.4`) mientras Chat Completions solo devuelve `TextContent` |
| `Should_Compare_Local_Compaction_In_ChatCompletions_And_ResponsesApi` | Compara compactación local en Chat Completions vs Responses API con `storedOutputEnabled = false` |

### Módulo 07 — Proveedores de Contexto (`Tests/07_ContextProviders.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Inject_System_Info_Via_Context_Provider` | Inyecta fecha/hora del sistema con `AIContextProvider` |
| `Should_Combine_Multiple_Context_Providers` | Combina información del sistema y guardrails de seguridad |
| `Should_Track_Session_State_In_Provider` | Mantiene contador de interacciones en `session.StateBag` |

### Módulo 08 — Pipeline y Middleware (`Tests/08_AgentPipelineMiddleware.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Execute_Middleware_Before_And_After` | Middleware de logging antes y después de la ejecución |
| `Should_Chain_Multiple_Middleware` | Cadena de 3 middlewares en patrón cebolla |
| `Should_Use_Middleware_To_Track_With_Metadata` | Captura metadatos del mensaje entrante |

### Módulo 09 — Introducción a Microsoft Foundry Agent Service y Gobernanza (`Tests/09_FoundryAgents.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Direct_Inference_With_Foundry_Client` | Inferencia directa con `AIProjectClient.AsAIAgent(model, ...)` |
| `Should_Use_Foundry_BuiltIn_Tools` | Herramientas integradas de Foundry (`CreateCodeInterpreterTool`, `CreateWebSearchTool`) |
| `Should_Use_Foundry_Agent_With_Local_Function_Tools` | Agente de Foundry combinado con función local C# (`ObtenerClima`) |
| `Should_Create_And_Run_Versioned_Foundry_Agent` | Ejemplo sencillo 1: crea el agente en el laboratorio (`EnsureFoundryAgent`) y lo manda a llamar sin volverlo a crear (`GetExistingFoundryAgent`) |
| `Should_Call_Second_Specialist_Agent_In_Foundry_Without_Recreating` | Ejemplo sencillo 2: registra un especialista (`foundry-arquitecto-ia`) y lo manda a llamar dos veces seguidas sin recrearlo |
| `Should_Maintain_Multi_Turn_Session_With_Foundry_Agent` | Conversación multi-turno con sesión sobre `FoundryAgent` recuperado sin recrear |
| `Should_Compare_Direct_Foundry_Client_And_Managed_Foundry_Agent` | Comparación lado a lado entre inferencia directa y agente gobernado en Foundry |

### Módulo 10 — Orchestration: Sequential con Agentes de Foundry (`Tests/10_OrchestrationSequential.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Basic_Sequential_Pipeline_Analista_To_Writer` | Pipeline básico con agentes de Foundry: `analista` → `writer` |
| `Should_Stream_Three_Agent_Sequential_Pipeline_Analista_Writer_Editor` | Streaming en tiempo real con agentes de Foundry: `analista` → `writer` → `editor` |
| `Should_Chain_Only_Agent_Responses_In_Translation_Pipeline` | Cadena de traducción Español → Inglés → Francés donde cada agente solo ve al anterior |
| `Should_Pause_Sequential_Pipeline_For_Human_In_The_Loop_Review` | Pausa el pipeline secuencial tras `writer-hitl` con `RequestInfoEvent` y continúa tras aprobar |

### Módulo 11 — Orchestration: Concurrent con Agentes de Foundry (`Tests/11_OrchestrationConcurrent.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Concurrent_FanOut_With_Three_Experts` | Fan-out paralelo con 3 expertos en Foundry (`researcher`, `marketer`, `legal`) |
| `Should_Consolidate_Concurrent_Results_With_Custom_Aggregator_LLM` | Agregador custom + síntesis ejecutiva con agente `summarizer` en Foundry |
| `Should_Stream_Concurrent_Intermediate_Outputs` | Streaming concurrente agrupado por autor |

### Módulo 12 — Orchestration: Handoff con Agentes de Foundry (`Tests/12_OrchestrationHandoff.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Build_Handoff_Workflow_With_Restricted_Routes` | Configura rutas de handoff restringidas entre triaje y especialistas de Foundry |
| `Should_Run_Autonomous_Handoff_For_Order_Refund` | Handoff autónomo desde `triage-agent` hacia `refund-agent` |
| `Should_Handle_Multi_Turn_Customer_Support_With_Handoffs` | Simulación multi-turno cambiando de especialista según la consulta |

### Módulo 13 — Orchestration: Group Chat con Agentes de Foundry (`Tests/13_OrchestrationGroupChat.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_GroupChat_With_RoundRobin_Selector` | Group chat con `RoundRobinGroupChatManager` (`Researcher` ↔ `Writer`) |
| `Should_Run_GroupChat_With_Content_Based_Selector` | Selector custom basado en el último autor (`ContentBasedGroupChatManager`) |
| `Should_Run_GroupChat_With_LLM_Orchestrator_Agent` | Orquestador basado en agente LLM (`Orchestrator`) en Foundry |
| `Should_Run_Development_Team_Meeting_With_AI_TechLead_Moderator` | Junta técnica de 4 agentes (`Arquitecto`, `Desarrollador`, `DBA`, `ProjectManager`) moderada por `TechLead` en Foundry |

### Módulo 14 — Workflows: Ejecutores (`Tests/14_WorkflowsExecutors.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Sequential_Workflow_With_Two_Executors` | Pipeline secuencial de 2 ejecutores |
| `Should_Run_Three_Executor_Pipeline` | Pipeline de 3 ejecutores encadenados |
| `Should_Share_State_Between_Executors` | Estado compartido vía `QueueStateUpdateAsync` / `ReadStateAsync` |

### Módulo 15 — Workflows: Edges Condicionales (`Tests/15_WorkflowsEdges.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Route_Through_Direct_Edges` | Enrutamiento directo secuencial |
| `Should_Route_Conditionally_To_Positive_Handler` | Bifurcación condicional → ruta positiva |
| `Should_Route_Conditionally_To_Negative_Handler` | Bifurcación condicional → ruta negativa |
| `Should_Route_With_Switch_Case_Edge_Group` | Enrutamiento multi-rama con `AddSwitch` (`high`, `medium`, `default`) |
| `Should_Fan_Out_With_Multi_Selection_Edge_Group` | Fan-out dinámico con `AddFanOutEdge<ContentMessage>` (`Logger`, `Notifier`, `Archiver`) |

### Módulo 16 — Workflows: Eventos y Loops (`Tests/16_WorkflowsEvents.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Capture_Executor_Completed_Events` | Captura eventos `ExecutorCompletedEvent` |
| `Should_Capture_Workflow_Output_Event` | Captura el evento `WorkflowOutputEvent` |
| `Should_Execute_Loop_Until_Number_Found` | Loop convergente de búsqueda binaria (`Guesser` ↔ `Judge`) |

### Módulo 17 — Múltiples Agentes de Foundry Coordinados Manualmente (`Tests/17_MultipleAgents.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Writer_And_Critic_Sequentially` | Escritor genera, Crítico evalúa secuencialmente (agentes en Foundry) |
| `Should_Run_Three_Agent_Pipeline` | Pipeline manual: Redactor → Traductor → Resumidor |
| `Should_Run_Multiple_Agents_On_Same_Input` | Fan-out paralelo con `Task.WhenAll` |

### Módulo 18 — Agentes de Foundry en Workflows (`Tests/18_AgentsInWorkflows.cs`)
| Prueba | Descripción |
|--------|-------------|
| `Should_Run_Sequential_Agent_Workflow` | Pipeline secuencial con `AgentWorkflowBuilder.BuildSequential` |
| `Should_Run_Concurrent_Agent_Workflow` | Agentes concurrentes con `AgentWorkflowBuilder.BuildConcurrent` |
| `Should_Run_GroupChat_Agent_Workflow` | Group chat round-robin con `CreateGroupChatBuilderWith` |
| `Should_Run_Agent_Workflow_With_Manual_Edges` | Grafo manual con `BindAsExecutor` + `AddEdge` |
| `Should_Route_Conditionally_To_Negative_Agent` | Enrutamiento condicional con agentes de Foundry |

