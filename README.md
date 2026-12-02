<div align="center">

# 🤖 Taller Práctico de Microsoft Agent Framework · Edición C# & Microsoft Foundry

### Construye, orquesta y despliega sistemas multi-agente con razonamiento en .NET 9 (con espejo 1:1 en Python)

![.NET 9](https://img.shields.io/badge/.NET%209-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C# 13](https://img.shields.io/badge/C%23%2013-239120?style=for-the-badge&logo=csharp&logoColor=white)
![Microsoft Azure](https://img.shields.io/badge/Microsoft%20Foundry-0078D4?style=for-the-badge&logo=microsoftazure&logoColor=white)
![Python](https://img.shields.io/badge/Python%203.10+-3776AB?style=for-the-badge&logo=python&logoColor=white)
![GitHub Copilot](https://img.shields.io/badge/GitHub%20Copilot-000000?style=for-the-badge&logo=githubcopilot&logoColor=white)

![Duración](https://img.shields.io/badge/Duración-3%20h-success)
![Módulos](https://img.shields.io/badge/Módulos-19%20(00→18)-blue)
![Pruebas](https://img.shields.io/badge/Pruebas%20xUnit-73%20ejecutables-brightgreen)
![Método](https://img.shields.io/badge/Método-Código%20ejecutable%20%2B%20Copilot-black)
![Idioma](https://img.shields.io/badge/Idioma-Español-yellow)

**Este repositorio contiene 19 módulos progresivos y 73 pruebas funcionales en C# (más 19 Jupyter Notebooks idénticos en Python). Tu trabajo: conectarlo a tu proyecto de Microsoft Foundry, ejecutar cada módulo, entender la arquitectura y extenderlo con GitHub Copilot.**

</div>

---

## 📑 Tabla de contenidos

| | Sección | ⏱️ |
|---|---------|----|
| 🎯 | [Qué vas a construir y aprender](#-qué-vas-a-construir-y-aprender) | — |
| 🗺️ | [Cómo está armado el taller](#️-cómo-está-armado-el-taller) | 5 min |
| 🏢 | [Módulo 0 · Antes de empezar (Setup en Azure y local)](#-módulo-0--antes-de-empezar) | 15 min |
| 1️⃣ | [Bloque 1 · Fundamentos del Agente (Módulos 00 → 05)](#1️⃣-bloque-1--fundamentos-del-agente-módulos-00--05) | 35 min |
| 2️⃣ | [Bloque 2 · Memoria, Compactación, Contexto y Middleware (Módulos 06 → 08)](#2️⃣-bloque-2--memoria-compactación-contexto-y-middleware-módulos-06--08) | 35 min |
| 3️⃣ | [Bloque 3 · Introducción a Microsoft Foundry Agent Service y Gobernanza (Módulo 09)](#3️⃣-bloque-3--introducción-a-microsoft-foundry-agent-service-y-gobernanza-módulo-09) | 25 min |
| 4️⃣ | [Bloque 4 · Orquestaciones Multi-Agente con Agentes de Foundry Agent Service (Módulos 10 → 13)](#4️⃣-bloque-4--orquestaciones-multi-agente-con-agentes-de-foundry-agent-service-módulos-10--13) | 45 min |
| 5️⃣ | [Bloque 5 · Workflows Determinísticos y Grafo de Agentes de Foundry (Módulos 14 → 18)](#5️⃣-bloque-5--workflows-determinísticos-y-grafo-de-agentes-de-foundry-módulos-14--18) | 30 min |
| 🤖 | [Retos prácticos con GitHub Copilot](#-retos-prácticos-con-github-copilot) | 20 min |
| 🐍 | [Espejo 1:1 en Python (Jupyter Notebooks)](#-espejo-11-en-python-jupyter-notebooks) | Opcional |
| 🩺 | [Problemas frecuentes (Troubleshooting)](#-problemas-frecuentes) | — |
| 🎓 | [Para quien imparte el taller](#-para-quien-imparte-el-taller) | — |

---

## 🎯 Qué vas a construir y aprender

| | Capacidad práctica que dominarás |
|---|-----------------------------------|
| 🧠 | **Responses API + Razonamiento (`gpt-5.4`)**: configurar `ReasoningChatClient` para exponer el resumen de pensamiento (`TextReasoningContent`) en tiempo real |
| 🎯 | **Salida estructurada tipada (`RunAsync<T>`)**: obtener objetos C# complejos y anidados con validación de esquema JSON automática |
| 🔧 | **Function Tools y Human-in-the-Loop (HITL)**: conectar métodos C# con `[Description]` y pausar ejecuciones sensibles con `ApprovalRequiredAIFunction` |
| 🖼️ | **Agentes Multimodales**: analizar imágenes por URL pública (`UriContent`) y en memoria base64 (`DataContent`) |
| 🗜️ | **Sesiones persistentes y Compactación de Historial**: controlar la ventana de contexto con `SlidingWindow`, `Summarization` (con LLM) y `PipelineCompactionStrategy` |
| 🧅 | **Context Providers y Middleware**: inyectar fecha/hora, guardrails de seguridad y telemetría en capas tipo cebolla (`AsBuilder().Use(...)`) |
| 🎼 | **Los 4 patrones de Orquestación Multi-Agente**: `Sequential`, `Concurrent` (con agregador LLM), `Handoff` (triaje y especialistas) y `Group Chat` (moderador IA) |
| 🔀 | **Workflows determinísticos y grafos dirigidos**: `Executor<TIn, TOut>`, `AddSwitch` (Switch-Case), `AddFanOutEdge` (Multi-Selection), bucles convergentes y `BindAsExecutor` |
| 🏭 | **Microsoft Foundry Agents**: combinar inferencia directa (`AIProjectClient.AsAIAgent`), herramientas hospedadas (`CodeInterpreter`, `WebSearch`) y agentes versionados (`FoundryAgent`) |

---

## 🗺️ Cómo está armado el taller

### 🧩 Cinco bloques progresivos sobre una sola abstracción: `AIAgent`

La filosofía del **Microsoft Agent Framework** (`Microsoft.Agents.AI`) es que **todo es un `AIAgent`** respaldado por un `IChatClient` estándar de `Microsoft.Extensions.AI`. Cambias el proveedor, agregas middleware o conectas agentes en un grafo sin reescribir tu lógica.

```mermaid
flowchart TB
    subgraph CFG["⚙️ Configuración Central · Helpers/TestConfiguration.cs"]
      direction LR
      C1["AzureOpenAIClient<br/>GetResponsesClient()"] --> C2["ReasoningChatClient<br/>Effort + Summary"]
      C3["AIProjectClient<br/>Microsoft Foundry"] --> C4["FoundryAgent /<br/>Inferencia Directa"]
    end

    subgraph B1["1️⃣ Bloque 1 · Fundamentos (00→05)"]
      direction LR
      M00["00 · Creación<br/>AsAIAgent"] --> M01["01 · Streaming<br/>+ Razonamiento"]
      M01 --> M02["02 · Salida<br/>Estructurada"]
      M02 --> M03["03 · Function<br/>Tools"]
      M03 --> M04["04 · Aprobación<br/>HITL"]
      M04 --> M05["05 · Visión<br/>Multimodal"]
    end

    subgraph B2["2️⃣ Bloque 2 · Memoria y Pipeline (06→08)"]
      direction LR
      M06["06 · Sesiones y<br/>Compactación"] --> M07["07 · Context<br/>Providers"]
      M07 --> M08["08 · Middleware<br/>(Cebolla)"]
    end

    subgraph B3["3️⃣ Bloque 3 · Introducción a Foundry Agent Service (09)"]
      direction LR
      M09A["09.1 · Crear Agente<br/>Versionado en Foundry"] --> M09B["09.2 · Mandar a Llamar<br/>SIN Recrear (GetAgent)"]
      M09B --> M09C["09.3 · Sesiones y Tools<br/>en Foundry"]
    end

    subgraph B4["4️⃣ Bloque 4 · Orquestaciones con Agentes de Foundry (10→13)"]
      direction LR
      M10["10 · Sequential<br/>(FoundryAgent)"] --> M11["11 · Concurrent<br/>(FoundryAgent)"]
      M11 --> M12["12 · Handoff<br/>(FoundryAgent)"]
      M12 --> M13["13 · Group Chat<br/>(FoundryAgent)"]
    end

    subgraph B5["5️⃣ Bloque 5 · Workflows y Grafos de Agentes (14→18)"]
      direction LR
      M14["14 · Executors"] --> M15["15 · Edges /<br/>Switch / FanOut"]
      M15 --> M16["16 · Eventos<br/>y Loops"]
      M16 --> M17["17 · Multi-Agente<br/>Foundry"]
      M17 --> M18["18 · Agentes Foundry<br/>en WorkflowBuilder"]
    end

    CFG --> B1
    B1 --> B2
    B2 --> B3
    B3 --> B4
    B4 --> B5
    style C2 fill:#0078D4,color:#fff
    style C4 fill:#512BD4,color:#fff
    style M06 fill:#2DA44E,color:#fff
    style M13 fill:#2DA44E,color:#fff
    style M09A fill:#CF222E,color:#fff
    style M09B fill:#CF222E,color:#fff
    style M09C fill:#CF222E,color:#fff
```

### 📂 Estructura del repositorio

```text
.
├── README.md                            Esta guía paso a paso del taller
├── .github/
│   └── copilot-instructions.md          Instrucciones de arquitectura para GitHub Copilot
├── docs/
│   └── PROVIDERS_Y_RAZONAMIENTO.md      Guía profunda: Responses API vs Chat Completions y Razonamiento
├── 01-AgentFramework-CSharp/            🔷 TALLER PRINCIPAL EN C# (.NET 9 + xUnit)
│   ├── AgentFrameworkWorkshop.sln       Solución .NET 9 lista para Visual Studio / VS Code
│   ├── 01-AgentFramework-CSharp.csproj  Paquetes Microsoft.Agents.AI 1.5, Workflows 1.1, Foundry 1.5
│   ├── appsettings.json                 Plantilla de configuración
│   ├── appsettings.Development.json     Tus endpoints locales (ignorado por Git)
│   ├── WORKSHOP.md                      Índice rápido de las 70 pruebas
│   ├── Helpers/
│   │   └── TestConfiguration.cs         ReasoningChatClient + fábricas de IChatClient y AIProjectClient
│   └── Tests/                           Los 19 módulos ejecutables (00 → 18)
│       ├── 00_BasicAgentCreation.cs
│       ├── ...
│       ├── 09_FoundryAgents.cs          Introducción a Foundry Agent Service y Gobernanza
│       ├── 10_OrchestrationSequential.cs
│       ├── ...
│       └── 18_AgentsInWorkflows.cs
└── 01-AgentFramework-Python/            🐍 ESPEJO 1:1 EN PYTHON (Jupyter Notebooks)
    ├── requirements.txt
    ├── .env.example
    ├── helpers/config.py
    └── notebooks/                       19 notebooks interactivos (00 → 18)
```

> [!TIP]
> **¿No tienes un recurso de Azure OpenAI a la mano todavía?** Los **Módulos 14, 15 y 16** (Workflows determinísticos) se ejecutan **100 % en local sin consumir tokens ni requerir credenciales**. Puedes correrlos ahora mismo con:
> ```bash
> dotnet test --filter "FullyQualifiedName~_14_|FullyQualifiedName~_15_|FullyQualifiedName~_16_"
> ```

---

## 🏢 Módulo 0 · Antes de empezar

> ⏱️ **15 minutos**

### 1 · Qué necesitas

| Requisito | Detalle | Comprobación |
|-----------|---------|--------------|
| 🟣 **.NET 9.0 SDK** | Requerido para compilar y correr las pruebas xUnit | `dotnet --version` |
| ☁️ **Azure CLI** | Para autenticarte sin llaves mediante `DefaultAzureCredential` | `az version` |
| 🏭 **Proyecto en Microsoft Foundry** | Recurso `AIServices` con un proyecto creado y un modelo de razonamiento desplegado (recomendado: **`gpt-5.4`**) | [ai.azure.com](https://ai.azure.com) |
| 💻 **VS Code o Visual Studio 2022** | Con la extensión **C# Dev Kit** y **GitHub Copilot** | — |

---

### 2 · Prepara tu modelo con razonamiento en Microsoft Foundry

El taller aprovecha las capacidades de la **Responses API** con **razonamiento** (`gpt-5.4`). Necesitas:
1. Un recurso de **Microsoft Foundry** (`Microsoft.CognitiveServices/accounts` kind `AIServices`) y un **Proyecto** (ej. `ProjectSE`).
2. Un despliegue del modelo **`gpt-5.4`** (SKU `GlobalStandard`).
3. **Tres roles RBAC de plano de datos** asignados a tu usuario sobre el recurso de Foundry.

> [!IMPORTANT]
> **El rol `Owner` de la suscripción NO basta.** En Azure, `Owner` solo otorga permisos de gestión ARM (`actions`), pero **no** permisos de datos (`dataActions`) para invocar modelos o crear agentes en Foundry. Sin los roles de abajo recibirás `HTTP 403 PermissionDenied`.

| Rol RBAC requerido en el recurso de Foundry | Para qué sirve |
|---|---|
| **Cognitive Services OpenAI User** | Invocar inferencia sobre `/openai/v1/responses` y `chat/completions` |
| **Cognitive Services User** | Operaciones generales del recurso Cognitive Services / AI Services |
| **Azure AI Developer** | Crear y ejecutar agentes versionados en el proyecto de Microsoft Foundry (Módulo 18) |

<details>
<summary>⚡ <b>Atajo con Azure CLI (PowerShell)</b> · Despliega <code>gpt-5.4</code> y asigna los 3 roles en 1 minuto</summary>

Ejecuta estos comandos en PowerShell reemplazando los valores de tu suscripción, grupo de recursos y nombre de tu cuenta de Foundry:

```powershell
# 1. Inicia sesión y selecciona tu suscripción
az login
$SUBSCRIPTION_ID = "<TU-SUBSCRIPTION-ID>"
$RESOURCE_GROUP  = "<TU-RESOURCE-GROUP>"      # ej. rg-demofoundry
$FOUNDRY_ACCOUNT = "<TU-RECURSO-FOUNDRY>"     # ej. DemoFroundrySE

az account set --subscription $SUBSCRIPTION_ID

# 2. Despliega el modelo de razonamiento gpt-5.4 (GlobalStandard)
az cognitiveservices account deployment create `
  -g $RESOURCE_GROUP `
  -n $FOUNDRY_ACCOUNT `
  --deployment-name gpt-5.4 `
  --model-name gpt-5.4 `
  --model-version "2026-03-05" `
  --model-format OpenAI `
  --sku-capacity 100 `
  --sku-name GlobalStandard

# 3. Asigna los 3 roles de datos a tu usuario actual
$USER_OBJECT_ID = az ad signed-in-user show --query id -o tsv
$SCOPE = "/subscriptions/$SUBSCRIPTION_ID/resourceGroups/$RESOURCE_GROUP/providers/Microsoft.CognitiveServices/accounts/$FOUNDRY_ACCOUNT"

az role assignment create --assignee $USER_OBJECT_ID --role "Cognitive Services OpenAI User" --scope $SCOPE
az role assignment create --assignee $USER_OBJECT_ID --role "Cognitive Services User"        --scope $SCOPE
az role assignment create --assignee $USER_OBJECT_ID --role "Azure AI Developer"             --scope $SCOPE
```

</details>

---

### 3 · Configura `appsettings.Development.json` (Con `ApiKey` o con `az login`)

1. Crea una copia de `01-AgentFramework-CSharp/appsettings.json` llamada **`01-AgentFramework-CSharp/appsettings.Development.json`** (este archivo está en `.gitignore` para que nunca subas tus endpoints o llaves por accidente):

```powershell
Copy-Item 01-AgentFramework-CSharp\appsettings.json 01-AgentFramework-CSharp\appsettings.Development.json
```

2. El taller soporta **dos modos de autenticación** tanto para los **modelos (Módulos 00 → 08)** como para el **proyecto de Microsoft Foundry y sus agentes gobernados (Módulos 09 → 18)**:

| Modo | Cuándo usarlo | Qué configurar |
|---|---|---|
| **🔑 Opción A · Con `ApiKey`** *(Participantes sin acceso a la suscripción)* | Cuando el instructor comparte un recurso/proyecto de Foundry y los participantes **no tienen acceso RBAC ni `az login`** en esa suscripción | Pon la llave en `"ApiKey": "<TU-API-KEY>"` dentro de `appsettings.Development.json` (o en `AZURE_OPENAI_API_KEY` en `.env` para Python) |
| **☁️ Opción B · Con `az login` (`DefaultAzureCredential`)** *(Instructores / Propietarios)* | Cuando tienes permisos RBAC en la suscripción y deseas crear o actualizar versiones de agentes en el catálogo de Foundry | Deja `"ApiKey": ""` vacío y ejecuta `az login` |

```json
{
  "AzureOpenAI": {
    "Endpoint": "https://<tu-recurso>.services.ai.azure.com/",
    "EndpointProject": "https://<tu-recurso>.services.ai.azure.com/api/projects/<tu-proyecto>",
    "ApiKey": "<OPCIONAL-PON-AQUI-LA-KEY-SI-NO-TIENES-AZ-LOGIN>",
    "DeploymentName": "gpt-5.4",
    "UseResponsesApi": true,
    "ReasoningEffort": "low",
    "ReasoningSummary": "detailed",
    "FoundryAgentName": "mi-agente-taller"
  }
}
```

> [!TIP]
> **¿Cómo funciona `ApiKey` con el proyecto de Microsoft Foundry (`Módulos 09 → 18`)?**
> Cuando defines `ApiKey` (o `AZURE_OPENAI_API_KEY`), `TestConfiguration.cs` y `helpers/config.py` inyectan automáticamente la llave tanto en el cliente de modelos como en el cliente del proyecto de Foundry (`AIProjectClient` / `FoundryChatClient` / `FoundryAgent`), invocando los agentes gobernados ya publicados en el proyecto (`/api/projects/<proyecto>/openai/v1/responses` con `agent_reference`) sin requerir `az login`.

---

### 4 · Verifica que todo funciona

Ejecuta el **Módulo 00** para comprobar tu conexión y credenciales:

```powershell
dotnet test --filter "FullyQualifiedName~_00_" --logger "console;verbosity=detailed"
```

Deberías ver las **3 pruebas en verde (✅)**:
- `Should_Create_Agent_With_Custom_Options`
- `Should_Create_Agent_And_Get_Basic_Response`
- `Should_Create_Agent_With_AsAIAgent_Extension`

---

## 1️⃣ Bloque 1 · Fundamentos del Agente (Módulos 00 → 05)

> ⏱️ **35 minutos** · Archivos: `00_BasicAgentCreation.cs` a `05_Multimodal.cs`

### 🎯 Qué vas a aprender en este bloque

Cómo crear un `AIAgent`, ejecutarlo en modo completo o en streaming recibiendo el **resumen de razonamiento** del modelo, forzar salidas JSON tipadas con `RunAsync<T>`, darle herramientas C# (`AIFunction`), proteger acciones críticas con **aprobación humana (HITL)** y analizar imágenes.

```mermaid
sequenceDiagram
    participant U as Tu Código (xUnit)
    participant A as AIAgent
    participant R as ReasoningChatClient
    participant F as Microsoft Foundry (gpt-5.4)
    U->>A: RunStreamingAsync(prompt, session)
    A->>R: GetStreamingResponseAsync(messages, options)
    R->>F: POST /openai/v1/responses (reasoning.effort=low, summary=detailed)
    F-->>U: 🧠 TextReasoningContent (resumen de pensamiento)
    F-->>A: 🔧 FunctionCallContent (si requiere tool)
    A-->>U: 🔔 ToolApprovalRequestContent (si tiene ApprovalRequiredAIFunction)
    U->>A: CreateResponse(approved: true)
    F-->>U: 💬 TextContent (respuesta final token por token)
```

### 🔍 Conceptos prácticos clave en C#

#### A. Streaming + Captura de Razonamiento (`01_RunningAgents.cs`)
Con la **Responses API** y un modelo de razonamiento (`gpt-5.4`), cada `AgentResponseUpdate` expone una colección `Contents` donde llegan por separado los fragmentos de pensamiento (`TextReasoningContent`) y los fragmentos de respuesta (`TextContent`):

```csharp
await foreach (AgentResponseUpdate update in agent.RunStreamingAsync("Explica la fotosíntesis.", session))
{
    foreach (var content in update.Contents)
    {
        if (content is TextReasoningContent reasoning && !string.IsNullOrEmpty(reasoning.Text))
        {
            _output.WriteLine($"🧠 Pensando: {reasoning.Text}");
        }
    }

    if (!string.IsNullOrEmpty(update.Text))
    {
        fullResponse.Append(update.Text);
    }
}
```

#### B. Salida Estructurada sin configuración manual (`02_StructuredOutput.cs`)
No necesitas construir esquemas JSON a mano: `agent.RunAsync<T>(prompt, session)` inspecciona tu clase C# y sus atributos `[Description]` / `[JsonPropertyName]` y devuelve `response.Result` ya deserializado:

```csharp
AgentResponse<SentimentAnalysis> response = await agent.RunAsync<SentimentAnalysis>(
    "¡Me encanta este nuevo Agent Framework! Hace que construir agentes de IA sea mucho más fácil y divertido.",
    session);

Console.WriteLine($"{response.Result.Sentiment} ({response.Result.Confidence:P0})");
```

#### C. Ciclo completo Human-in-the-Loop (`04_ToolApproval.cs`)
Al envolver un `AIFunction` con `new ApprovalRequiredAIFunction(tool)`, el agente **no ejecuta** la función de inmediato: devuelve un `ToolApprovalRequestContent` dentro de `response.Messages`. Tu código decide si aprueba (`CreateResponse(approved: true)`) o rechaza (`false`) y reanuda la ejecución:

```csharp
var approvalRequests = result.Messages
    .SelectMany(m => m.Contents)
    .OfType<ToolApprovalRequestContent>()
    .ToList();

foreach (var req in approvalRequests)
{
    var decision = req.CreateResponse(approved: true);
    result = await agent.RunAsync([new ChatMessage(ChatRole.User, [decision])], session);
}
```

### 📋 Pruebas del Bloque 1

| Módulo | Archivo | Pruebas incluidas | Comando para correrlo |
|---|---|---|---|
| **00** | `00_BasicAgentCreation.cs` | • `Should_Create_Agent_With_Custom_Options`<br/>• `Should_Create_Agent_And_Get_Basic_Response`<br/>• `Should_Create_Agent_With_AsAIAgent_Extension` | `dotnet test --filter "FullyQualifiedName~_00_"` |
| **01** | `01_RunningAgents.cs` | • `Should_Run_Agent_And_Get_Complete_Response`<br/>• `Should_Stream_Response_Token_By_Token`<br/>• `Should_Run_Agent_With_Custom_Run_Options` | `dotnet test --filter "FullyQualifiedName~_01_"` |
| **02** | `02_StructuredOutput.cs` | • `Should_Return_Structured_Sentiment_Analysis`<br/>• `Should_Return_Structured_Nested_Object` | `dotnet test --filter "FullyQualifiedName~_02_"` |
| **03** | `03_FunctionTools.cs` | • `Should_Use_Single_Function_Tool`<br/>• `Should_Select_Appropriate_Tool_From_Multiple`<br/>• `Should_Use_Inline_Lambda_Tools`<br/>• `Should_Use_Lights_Plugin_Tools` | `dotnet test --filter "FullyQualifiedName~_03_"` |
| **04** | `04_ToolApproval.cs` | • `Should_Require_Approval_Before_Sending_Email`<br/>• `Should_Mix_Normal_And_Approval_Tools` | `dotnet test --filter "FullyQualifiedName~_04_"` |
| **05** | `05_Multimodal.cs` | • `Should_Analyze_Image_From_Url`<br/>• `Should_Process_Text_And_Image_Together` | `dotnet test --filter "FullyQualifiedName~_05_"` |

### 🤖 Pídele a GitHub Copilot

```text
Explícame cómo funciona ApprovalRequiredAIFunction en 04_ToolApproval.cs y qué
ocurre si cambio approve: true por approve: false en AutoApproveAllAsync.
```

---

## 2️⃣ Bloque 2 · Memoria, Compactación, Contexto y Middleware (Módulos 06 → 08)

> ⏱️ **35 minutos** · Archivos: `06_ConversationsSessions.cs`, `07_ContextProviders.cs`, `08_AgentPipelineMiddleware.cs`

### 🎯 Qué vas a aprender en este bloque

Cómo mantener memoria conversacional con `AgentSession`, persistirla en JSON para bases de datos (como Cosmos DB o Redis), evitar que conversaciones largas agoten la ventana de tokens usando **estrategias de compactación**, inyectar contexto dinámico con `AIContextProvider` e interceptar llamadas con **Middleware**.

```mermaid
flowchart LR
    subgraph COMP["🗜️ PipelineCompactionStrategy (Módulo 06)"]
      direction LR
      S1["1. ToolResultCompaction<br/>(Gentil: colapsa resultados de tools)"] --> S2["2. SummarizationCompaction<br/>(Moderado: resume con LLM)"]
      S2 --> S3["3. SlidingWindowCompaction<br/>(Agresivo: ventana deslizante)"]
    end

    subgraph MW["🧅 Pipeline de Middleware (Módulo 08)"]
      direction LR
      W1["1. Logging"] --> W2["2. Timing (Stopwatch)"]
      W2 --> W3["3. Validation"]
      W3 --> AG["🤖 AIAgent"]
    end
```

### 🔍 Conceptos prácticos clave en C#

#### A. Las 3 estrategias de compactación (`06_ConversationsSessions.cs`)
En conversaciones largas, enviar todos los turnos históricos encarece cada llamada y degrada la atención del modelo. `Microsoft.Agents.AI.Compaction` incluye estrategias que se conectan a `InMemoryChatHistoryProvider` mediante `.AsChatReducer()`:

```csharp
var pipeline = new PipelineCompactionStrategy(
[
    new ToolResultCompactionStrategy(
        trigger: CompactionTriggers.HasToolCalls(),
        minimumPreservedGroups: 1),
    new SummarizationCompactionStrategy(
        chatClient: summarizerClient,
        trigger: CompactionTriggers.TokensExceed(250),
        minimumPreservedGroups: 2),
    new SlidingWindowCompactionStrategy(
        trigger: CompactionTriggers.TokensExceed(400),
        minimumPreservedTurns: 2)
]);

var historyProvider = new InMemoryChatHistoryProvider(new InMemoryChatHistoryProviderOptions
{
    ChatReducer = pipeline.AsChatReducer()
});
```

> [!IMPORTANT]
> **Por qué usamos `storedOutputEnabled: false` al probar compactación local:** La Responses API guarda por omisión el historial en el servidor (`store = true`, encadenando `previous_response_id`). Al pasar `storedOutputEnabled: false`, el servidor opera en modo *stateless* y es tu `InMemoryChatHistoryProvider` local (con su `ChatReducer`) quien gobierna qué mensajes recuerda el modelo.

#### B. Context Providers (`07_ContextProviders.cs`) vs Middleware (`08_AgentPipelineMiddleware.cs`)

| Necesidad | Usa | Cómo se implementa |
|---|---|---|
| Inyectar datos dinámicos al prompt (fecha, perfil de usuario, reglas de seguridad, contador por sesión) | **`AIContextProvider`** | Hereda de `AIContextProvider`, sobrescribe `ProvideAIContextAsync` y regístralo en `ChatClientAgentOptions.AIContextProviders` |
| Auditar tiempos, bloquear entradas inválidas, registrar logs antes/después de llamar al modelo | **Middleware (`AIAgentBuilder.Use`)** | `baseAgent.AsBuilder().Use(async (messages, session, options, next, ct) => { ... await next(...); ... }).Build()` |

### 📋 Pruebas del Bloque 2

| Módulo | Archivo | Pruebas incluidas | Comando para correrlo |
|---|---|---|---|
| **06** | `06_ConversationsSessions.cs` | • `Should_Not_Remember_Without_Session`<br/>• `Should_Maintain_Conversation_Context_With_Session`<br/>• `Should_Use_StateBag_For_Custom_Session_State`<br/>• `Should_Store_History_With_InMemoryChatHistoryProvider`<br/>• `Should_Serialize_And_Deserialize_Session`<br/>• `Should_Compact_History_With_SlidingWindowStrategy`<br/>• `Should_Compact_History_With_SummarizationStrategy`<br/>• `Should_Compact_History_With_PipelineStrategy`<br/>• 🆕 `Should_Compare_ChatCompletions_Vs_ResponsesApi_Session_State`<br/>• 🆕 `Should_Compare_ChatCompletions_Vs_ResponsesApi_Reasoning_Output`<br/>• 🆕 `Should_Compare_Local_Compaction_In_ChatCompletions_And_ResponsesApi` | `dotnet test --filter "FullyQualifiedName~_06_"` |
| **07** | `07_ContextProviders.cs` | • `Should_Inject_System_Info_Via_Context_Provider`<br/>• `Should_Combine_Multiple_Context_Providers`<br/>• `Should_Track_Session_State_In_Provider` | `dotnet test --filter "FullyQualifiedName~_07_"` |
| **08** | `08_AgentPipelineMiddleware.cs` | • `Should_Execute_Middleware_Before_And_After`<br/>• `Should_Chain_Multiple_Middleware`<br/>• `Should_Use_Middleware_To_Track_With_Metadata` | `dotnet test --filter "FullyQualifiedName~_08_"` |

---

## 3️⃣ Bloque 3 · Introducción a Microsoft Foundry Agent Service y Gobernanza (Módulo 09)

> ⏱️ **25 minutos** · Archivo C#: `09_FoundryAgents.cs` · Notebook Python: `09_foundry_agents.ipynb`

### 🎯 Por qué el Módulo 09 va justo antes de las orquestaciones (Módulos 10 → 18)

Después de dominar los fundamentos del agente individual (Bloque 1, `00`→`05`) y el pipeline de memoria/contexto/middleware (Bloque 2, `06`→`08`), llegamos al corazón de la propuesta empresarial de Microsoft: **la Gobernanza de IA con Microsoft Foundry Agent Service**.

Antes de orquestar múltiples agentes en los **Módulos 10 → 18**, en este **Módulo 09** aprendemos:
1. **Cómo crear/registrar un agente gobernado en Microsoft Foundry Agent Service dentro del mismo laboratorio (`EnsureFoundryAgent` / `ensure_foundry_agent`)**:
   Se publica el agente en el catálogo de Foundry con el modelo de razonamiento (`gpt-5.4` + `ReasoningEffort = low` + `ReasoningSummary = detailed`), sus instrucciones y sus herramientas. Si el agente ya existe con esa definición, se reutiliza su versión sin duplicarlo.
2. **Ejemplos sencillos de cómo mandar a llamar a esos agentes existentes SIN volverlos a crear (`GetExistingFoundryAgent` / `get_existing_foundry_agent`)**:
   Consultamos el agente directamente en Foundry (`admin.GetAgent(agentName)` en C# / `project.agents.get(agent_name)` en Python), comprobamos con `Assert` que su versión no cambió y lo invocamos en una o varias llamadas independientes y en sesiones multi-turno.

```mermaid
flowchart LR
    subgraph P1["🏛️ Paso 1 · Crear una vez en el Laboratorio"]
      A1["EnsureFoundryAgent()<br/>DeclarativeAgentDefinition + gpt-5.4"] --> F["☁️ Microsoft Foundry<br/>Agent Service (Catálogo v1)"]
    end

    subgraph P2["📥 Paso 2 · Mandar a Llamar SIN Recrear"]
      F --> G["GetExistingFoundryAgent()<br/>admin.GetAgent(name) → FoundryAgent"]
    end

    subgraph P3["🚀 Paso 3 · Usar en Módulos 09 y 10→18"]
      G --> R["Módulo 09: Llamadas directas<br/>y sesiones multi-turno"]
      G --> O["Módulos 10→18: Orquestaciones<br/>Sequential / Concurrent / Handoff / GroupChat"]
    end
```

### 💻 Ejemplo sencillo en C# y Python: Crear en el laboratorio y Mandar a Llamar sin Recrear

```csharp
// 🔷 C# (01-AgentFramework-CSharp/Tests/09_FoundryAgents.cs)

// 1️⃣ Crear/asegurar en el mismo laboratorio en Foundry Agent Service (con razonamiento gpt-5.4)
ProjectsAgentVersion createdVersion = TestConfiguration.EnsureFoundryAgent(
    agentName: "foundry-arquitecto-ia",
    description: "Arquitecto de soluciones de IA gobernado en Microsoft Foundry Agent Service",
    instructions: "Recomienda buenas prácticas de gobernanza y seguridad RBAC en español en 2 oraciones.");

// 2️⃣ Mandar a llamar al agente YA existente en Foundry SIN volverlo a crear y usando su sesión por defecto
ProjectsAgentRecord fetchedRecord = TestConfiguration.GetExistingFoundryAgentRecord("foundry-arquitecto-ia");
Assert.Equal(createdVersion.Version, fetchedRecord.GetLatestVersion().Version); // ¡Misma versión!

FoundryAgent agente = TestConfiguration.GetExistingFoundryAgent("foundry-arquitecto-ia");
AgentResponse response = await agente.RunAsync("¿Qué ventaja tiene versionar un agente en Foundry?");
```

```python
# 🐍 Python (01-AgentFramework-Python/notebooks/09_foundry_agents.ipynb)

# 1️⃣ Crear/asegurar en el mismo laboratorio en Foundry Agent Service (con razonamiento gpt-5.4)
_, arq_ver = await ensure_foundry_agent(
    agent_name="foundry-arquitecto-ia",
    description="Arquitecto de soluciones de IA gobernado en Microsoft Foundry Agent Service",
    instructions="Recomienda buenas prácticas de gobernanza y seguridad RBAC en español en 2 oraciones.",
)

# 2️⃣ Mandar a llamar al agente YA existente en Foundry SIN volverlo a crear
assert (await get_existing_foundry_agent_details("foundry-arquitecto-ia"))["version"] == arq_ver
agente = await get_existing_foundry_agent("foundry-arquitecto-ia")
response = await agente.run("¿Qué ventaja tiene versionar un agente en Foundry?")
```

### 📋 Pruebas del Bloque 3 (Módulo 09 · Introducción a Foundry Agent Service)

| Módulo | Archivo | Pruebas incluidas (7 pruebas) | Comando para correrlo |
|---|---|---|---|
| **09** | `09_FoundryAgents.cs` | • `Should_Run_Direct_Inference_With_Foundry_Client`<br/>• `Should_Use_Foundry_BuiltIn_Tools` (`CodeInterpreter` + `WebSearch`)<br/>• `Should_Use_Foundry_Agent_With_Local_Function_Tools`<br/>• `Should_Create_And_Run_Versioned_Foundry_Agent` *(Ejemplo sencillo 1: crear en el lab y mandar a llamar sin recrear)*<br/>• 🆕 `Should_Call_Second_Specialist_Agent_In_Foundry_Without_Recreating` *(Ejemplo sencillo 2: especialista llamado 2 veces sin recrear)*<br/>• `Should_Maintain_Multi_Turn_Session_With_Foundry_Agent`<br/>• `Should_Compare_Direct_Foundry_Client_And_Managed_Foundry_Agent` | `dotnet test --filter "FullyQualifiedName~_09_"` |

---

## 4️⃣ Bloque 4 · Orquestaciones Multi-Agente con Agentes de Foundry Agent Service (Módulos 10 → 13)

> ⏱️ **45 minutos** · Archivos: `10_OrchestrationSequential.cs` a `13_OrchestrationGroupChat.cs` (y notebooks `10` a `13` en Python)

### 🎯 Qué vas a aprender en este bloque

A partir de aquí vamos hablando paso a paso de **orquestación de agentes (`Sequential`, `Concurrent`, `Handoff` y `Group Chat`) utilizando los agentes de Microsoft Foundry Agent Service** que aprendimos a crear y llamar en el Módulo 09:
1. Primero se **crean/aseguran en el mismo laboratorio** los agentes especialistas en **Foundry Agent Service** (`TestConfiguration.EnsureFoundryAgent` en C# / `await ensure_foundry_agent` en Python).
2. Después, cada prueba **manda a llamar a esos agentes desde Foundry Agent Service** (`TestConfiguration.GetExistingFoundryAgent` / `await get_existing_foundry_agent`) **sin volverlos a crear**, verificando con `Assert.Equal` que la versión registrada en Foundry permanece intacta.

```mermaid
flowchart TB
    subgraph SEQ["10 · Sequential (FoundryAgent)"]
      direction LR
      SA["🔍 analista<br/>(Foundry)"] --> SW["✏️ writer<br/>(Foundry)"] --> SE["✨ editor<br/>(Foundry)"]
    end

    subgraph CONC["11 · Concurrent (FoundryAgent Fan-Out / Fan-In)"]
      direction LR
      CR["🔬 researcher<br/>(Foundry)"] & CM["📣 marketer<br/>(Foundry)"] & CL["⚖️ legal<br/>(Foundry)"] --> CS["📋 summarizer<br/>(Foundry)"]
    end

    subgraph HAND["12 · Handoff (FoundryAgent Rutas Restringidas)"]
      direction LR
      HT["🎧 triage-agent<br/>(Foundry)"] --> HO["📦 order-agent<br/>(Foundry)"]
      HT --> HRet["🔄 return-agent<br/>(Foundry)"]
      HRet --> HRef["💳 refund-agent<br/>(Foundry)"]
    end

    subgraph GC["13 · Group Chat (Junta Técnica en Foundry)"]
      direction TB
      TL["🧠 TechLead (Moderador Foundry)"]
      TL <--> GA["🏗️ Arquitecto"] & GD["👨‍💻 Desarrollador"] & GDBA["🗄️ DBA"] & GPM["📋 ProjectManager"]
    end
```

### 📊 ¿Cuándo elegir cada patrón de orquestación con Agentes de Foundry?

| Patrón | Builder en C# | Agentes en Foundry Agent Service | Ejemplo del taller |
|---|---|---|---|
| **Sequential** | `AgentWorkflowBuilder.BuildSequential(a, b, c)` | `analista`, `writer`, `editor`, `traductor-ingles`, `traductor-frances`, `writer-hitl` | Campaña publicitaria con pausa HITL y cadena de traducción (Módulo 10) |
| **Concurrent** | `AgentWorkflowBuilder.BuildConcurrent(agents, aggregator)` | `researcher`, `marketer`, `legal`, `summarizer` | Investigación de mercado + Marketing + Legal evaluando un lanzamiento en paralelo (Módulo 11) |
| **Handoff** | `AgentWorkflowBuilder.CreateHandoffBuilderWith(triage).WithHandoffs(...)` | `triage-agent`, `refund-agent`, `order-agent`, `return-agent` | Soporte de pedidos, devoluciones y reembolsos con reglas de transición (Módulo 12) |
| **Group Chat** | `AgentWorkflowBuilder.CreateGroupChatBuilderWith(managerFactory)` | `Researcher`, `Writer`, `Orchestrator`, `Arquitecto`, `Desarrollador`, `DBA`, `ProjectManager`, `TechLead` | Junta de diseño entre Arquitecto, Desarrollador, DBA y PM moderada por un TechLead IA (Módulo 13) |

### 📋 Pruebas del Bloque 4

| Módulo | Archivo | Pruebas incluidas (con Agentes de Foundry Agent Service) | Comando para correrlo |
|---|---|---|---|
| **10** | `10_OrchestrationSequential.cs` | • `Should_Run_Basic_Sequential_Pipeline_Analista_To_Writer`<br/>• `Should_Stream_Three_Agent_Sequential_Pipeline_Analista_Writer_Editor`<br/>• `Should_Chain_Only_Agent_Responses_In_Translation_Pipeline`<br/>• `Should_Pause_Sequential_Pipeline_For_Human_In_The_Loop_Review` | `dotnet test --filter "FullyQualifiedName~_10_"` |
| **11** | `11_OrchestrationConcurrent.cs` | • `Should_Run_Concurrent_FanOut_With_Three_Experts`<br/>• `Should_Consolidate_Concurrent_Results_With_Custom_Aggregator_LLM`<br/>• `Should_Stream_Concurrent_Intermediate_Outputs` | `dotnet test --filter "FullyQualifiedName~_11_"` |
| **12** | `12_OrchestrationHandoff.cs` | • `Should_Build_Handoff_Workflow_With_Restricted_Routes`<br/>• `Should_Run_Autonomous_Handoff_For_Order_Refund`<br/>• `Should_Handle_Multi_Turn_Customer_Support_With_Handoffs` | `dotnet test --filter "FullyQualifiedName~_12_"` |
| **13** | `13_OrchestrationGroupChat.cs` | • `Should_Run_GroupChat_With_RoundRobin_Selector`<br/>• `Should_Run_GroupChat_With_Content_Based_Selector`<br/>• `Should_Run_GroupChat_With_LLM_Orchestrator_Agent`<br/>• `Should_Run_Development_Team_Meeting_With_AI_TechLead_Moderator` | `dotnet test --filter "FullyQualifiedName~_13_"` |

---

## 5️⃣ Bloque 5 · Workflows Determinísticos y Grafo de Agentes de Foundry (Módulos 14 → 18)

> ⏱️ **30 minutos** · Archivos: `14_WorkflowsExecutors.cs` a `18_AgentsInWorkflows.cs`

### 🎯 Qué vas a aprender en este bloque

1. **Motor de grafos determinísticos (`WorkflowBuilder`, Módulos 14 → 16)**: crear nodos determinísticos (`Executor<TIn, TOut>`), compartir estado, enrutar con predicados (`AddEdge<T>`), usar `AddSwitch` (*Switch-Case*), hacer *fan-out* selectivo (`AddFanOutEdge<T>`) y construir bucles convergentes.
2. **Coordinación manual y grafos híbridos con Agentes de Foundry Agent Service (Módulos 17 y 18)**: cómo crear agentes en Foundry en el mismo laboratorio, mandarlos a llamar sin recrearlos y conectarlos con `Task.WhenAll` o como nodos de un `WorkflowBuilder` usando `agent.BindAsExecutor(...)`.

```mermaid
flowchart LR
    subgraph SW["🔀 Switch-Case (Módulo 15)"]
      R["PriorityRouter"] -- "priority == high" --> H["🔴 HighHandler"]
      R -- "priority == medium" --> M["🟡 MediumHandler"]
      R -- "WithDefault" --> D["🟢 DefaultHandler"]
    end

    subgraph LOOP["🔄 Loop Convergente (Módulo 16)"]
      G["GuesserExecutor<br/>(Búsqueda binaria)"] -- "int guess" --> J["JudgeNumberExecutor"]
      J -- "TooHigh / TooLow" --> G
      J -- "¡Acertó!" --> OUT["🎯 YieldOutputAsync"]
    end
```

### 📋 Pruebas del Bloque 5

| Módulo | Archivo | ¿Usa LLM? | Pruebas incluidas | Comando para correrlo |
|---|---|:-:|---|---|
| **14** | `14_WorkflowsExecutors.cs` | ❌ | • `Should_Run_Sequential_Workflow_With_Two_Executors`<br/>• `Should_Run_Three_Executor_Pipeline`<br/>• `Should_Share_State_Between_Executors` | `dotnet test --filter "FullyQualifiedName~_14_"` |
| **15** | `15_WorkflowsEdges.cs` | ❌ | • `Should_Route_Through_Direct_Edges`<br/>• `Should_Route_Conditionally_To_Positive_Handler`<br/>• `Should_Route_Conditionally_To_Negative_Handler`<br/>• `Should_Route_With_Switch_Case_Edge_Group`<br/>• `Should_Fan_Out_With_Multi_Selection_Edge_Group` | `dotnet test --filter "FullyQualifiedName~_15_"` |
| **16** | `16_WorkflowsEvents.cs` | ❌ | • `Should_Capture_Executor_Completed_Events`<br/>• `Should_Capture_Workflow_Output_Event`<br/>• `Should_Execute_Loop_Until_Number_Found` | `dotnet test --filter "FullyQualifiedName~_16_"` |
| **17** | `17_MultipleAgents.cs` | ✅ (Foundry) | • `Should_Run_Writer_And_Critic_Sequentially`<br/>• `Should_Run_Three_Agent_Pipeline`<br/>• `Should_Run_Multiple_Agents_On_Same_Input` (`Task.WhenAll`) | `dotnet test --filter "FullyQualifiedName~_17_"` |
| **18** | `18_AgentsInWorkflows.cs` | ✅ (Foundry) | • `Should_Run_Sequential_Agent_Workflow`<br/>• `Should_Run_Concurrent_Agent_Workflow`<br/>• `Should_Run_GroupChat_Agent_Workflow`<br/>• `Should_Run_Agent_Workflow_With_Manual_Edges`<br/>• `Should_Route_Conditionally_To_Negative_Agent` | `dotnet test --filter "FullyQualifiedName~_18_"` |

---

## 🤖 Retos prácticos con GitHub Copilot

Una vez que hayas ejecutado los módulos, abre **GitHub Copilot Chat** en VS Code o Visual Studio y realiza estos **4 retos prácticos** para afianzar el aprendizaje:

### Reto 1 · Nuevo Function Tool con Aprobación Humana (Módulos 03 y 04)
```text
En 01-AgentFramework-CSharp/Tests/04_ToolApproval.cs agrega una prueba llamada
Should_Reject_Destructive_Database_Drop que envuelva una herramienta DropTable con
ApprovalRequiredAIFunction, envíe approve: false usando AutoApproveAllAsync y verifique
que el agente informa que la operación fue cancelada por el usuario.
```

### Reto 2 · Nuevo Context Provider de Preferencias de Usuario (Módulo 07)
```text
En 01-AgentFramework-CSharp/Tests/07_ContextProviders.cs crea un UserPreferencesProvider
que inyecte el idioma preferido y nivel técnico del usuario desde session.StateBag, y
agrega un [Fact] que compruebe que el agente adapta su explicación al cambiar el nivel
de "Principiante" a "Arquitecto Senior".
```

### Reto 3 · Nuevo Especialista en Handoff (Módulo 11)
```text
En 01-AgentFramework-CSharp/Tests/11_OrchestrationHandoff.cs agrega un quinto agente
llamado warranty_agent con una herramienta CheckWarrantyStatus, conéctalo desde
triage_agent con .WithHandoffs y crea una prueba donde el cliente consulte la garantía
de su producto.
```

### Reto 4 · Auditor de Seguridad en la Junta de Equipo (Módulo 12)
```text
En 01-AgentFramework-CSharp/Tests/12_OrchestrationGroupChat.cs agrega un participante
llamado CISO (Chief Information Security Officer) a la junta técnica del equipo de
desarrollo para que evalúe riesgos de seguridad y cumplimiento (GDPR/ cifrado) del
sistema de notificaciones.
```

---

## 🐍 Espejo 1:1 en Python (Jupyter Notebooks)

¿Tu equipo trabaja también en Python o quieres comparar cómo se escribe exactamente el mismo patrón en ambos lenguajes? La carpeta [`01-AgentFramework-Python/`](./01-AgentFramework-Python/) contiene los **mismos 19 módulos (`00` → `18`)** como notebooks interactivos de Jupyter:

```powershell
cd 01-AgentFramework-Python
python -m venv .venv
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
copy .env.example .env
# Edita .env con tu AZURE_OPENAI_ENDPOINT y FOUNDRY_PROJECT_ENDPOINT

# Validar todos los notebooks automáticamente desde consola:
python validate_all_notebooks.py
```

Consulta [`01-AgentFramework-Python/README.md`](./01-AgentFramework-Python/README.md) y [`01-AgentFramework-Python/WORKSHOP.md`](./01-AgentFramework-Python/WORKSHOP.md) para la tabla completa de equivalencias C# ↔ Python.

---

## 🩺 Problemas frecuentes

| Síntoma | Causa | Solución |
|---|---|---|
| `HTTP 403 (PermissionDenied)` al correr pruebas contra Foundry | Tu usuario tiene rol `Owner` o `Contributor` ARM, pero le faltan los roles de **plano de datos** en el recurso de Foundry | Asigna `Cognitive Services OpenAI User`, `Cognitive Services User` y `Azure AI Developer` en el IAM del recurso de Foundry (ver [Módulo 0 · Paso 2](#2--prepara-tu-modelo-con-razonamiento-en-microsoft-foundry)) |
| `ChainedTokenCredential failed to retrieve a token` | No has iniciado sesión en Azure CLI o estás en el tenant equivocado | Ejecuta `az login --tenant <TU-TENANT-ID>` y `az account set --subscription <TU-SUBSCRIPTION-ID>` |
| Cambié `appsettings.Development.json` pero `dotnet test --no-build` sigue usando el valor viejo | `appsettings.Development.json` se copia a `bin/Debug/net9.0/` durante la compilación | Ejecuta `dotnet test` (sin `--no-build`) o `dotnet build` primero |
| `HTTP 400: Unsupported parameter: 'temperature' is not supported with this model` | En modelos de razonamiento (`gpt-5.4`) sobre Responses API, `temperature` solo se permite cuando `reasoning.effort = none` | `ReasoningChatClient` en `TestConfiguration.cs` ya lo resuelve automáticamente cambiando `Effort` a `None` cuando detecta `options.Temperature.HasValue` |
| En un workflow de agentes (`WatchStreamAsync`), el ciclo termina en el primer evento sin texto | `AgentResponseUpdateEvent` **hereda** de `WorkflowOutputEvent` en `Microsoft.Agents.AI.Workflows` 1.1.0 | Evalúa siempre `if (evt is AgentResponseUpdateEvent updateEvt)` **antes** de `else if (evt is WorkflowOutputEvent)` sin añadir condiciones extra en el `if` externo |
| La compactación local (`SlidingWindow` / `Summarization`) parece no olvidar turnos viejos | La Responses API tenía `StoredOutputEnabled = true` y el servidor recordaba el historial vía `previous_response_id` | Pasa `storedOutputEnabled: false` en `TestConfiguration.CreateAgent(options, storedOutputEnabled: false)` |

---

## 🎓 Para quien imparte el taller

| Tema | Recomendación |
|---|---|
| **Duración sugerida** | **3 horas** para recorrer los 5 bloques con calma y hacer 2 retos con Copilot. Si tienes una sesión de **90 minutos**, ejecuta los Módulos `00`, `01`, `03`, `04`, `06`, `09`, `12` y `18` |
| **Antes de la sesión** | Pide a los asistentes que tengan `.NET 9 SDK` instalado y el Módulo 0 validado (`dotnet test --filter "FullyQualifiedName~_00_"`). Si compartes un único proyecto de Foundry para el grupo, asigna los 3 roles RBAC a un grupo de Entra ID antes del taller |
| **Lectura complementaria** | Revisa [`docs/PROVIDERS_Y_RAZONAMIENTO.md`](./docs/PROVIDERS_Y_RAZONAMIENTO.md) para profundizar en las diferencias entre Chat Completions, Responses API y Microsoft Foundry |
| **Validación completa** | Antes de impartir el taller, corre `dotnet test AgentFrameworkWorkshop.sln`: las **69 pruebas** deben pasar en ~2 minutos |

<div align="center">

Hecho con ❤️, **Microsoft Agent Framework**, **Microsoft Foundry** y **GitHub Copilot** · Licencia MIT

</div>
