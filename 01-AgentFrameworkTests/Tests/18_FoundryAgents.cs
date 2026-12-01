using System.ComponentModel;
using System.Text;
using AgentFrameworkTests.Helpers;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using OpenAI.Responses;
using Xunit;
using Xunit.Abstractions;

#pragma warning disable OPENAI001 // Responses / Foundry tool APIs are experimental in this SDK.

namespace AgentFrameworkTests.Tests;

/// <summary>
/// Módulo 18 (Bloque de Gobernanza de IA): Agentes Empresariales con Microsoft Foundry Agent Service.
/// Demuestra el ciclo completo de Gobernanza de IA en Microsoft Foundry:
/// 1. Inferencia directa con AIProjectClient.AsAIAgent(model, ...) y herramientas hospedadas/locales
/// 2. Crear/registrar un agente versionado con razonamiento (gpt-5.4) en Foundry Agent Service en el mismo laboratorio
/// 3. Mandar a llamar el agente registrado desde Foundry (GetAgent -> AsAIAgent) SIN volverlo a crear
/// 4. Orquestar múltiples agentes gobernados en Foundry Agent Service (Sequential y Concurrent) recuperándolos sin recrearlos
/// </summary>
public class _18_FoundryAgents
{
    private readonly ITestOutputHelper _output;

    private const string InvestigadorAgentName = "foundry-investigador";
    private const string RedactorAgentName = "foundry-redactor";
    private const string RevisorGobernanzaAgentName = "foundry-revisor-gob";

    public _18_FoundryAgents(ITestOutputHelper output)
    {
        _output = output;
    }

    // ---------- Herramienta local para la prueba 1.2 ----------

    [Description("Obtiene el clima actual de una ciudad (simulado).")]
    private static string ObtenerClima(
        [Description("Nombre de la ciudad")] string ciudad)
    {
        var climas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["madrid"] = "☀️ 28°C, soleado",
            ["cdmx"] = "🌧️ 18°C, lluvia ligera",
            ["bogota"] = "⛅ 15°C, parcialmente nublado",
            ["bogotá"] = "⛅ 15°C, parcialmente nublado"
        };

        return climas.TryGetValue(ciudad.Trim(), out var info)
            ? info
            : $"No tengo datos del clima para {ciudad}";
    }

    /// <summary>
    /// Paso 1 del laboratorio: Crea/asegura el agente principal en Microsoft Foundry Agent Service (una sola vez).
    /// </summary>
    private static ProjectsAgentVersion EnsureLabMainAgentCreatedInFoundry()
    {
        return TestConfiguration.EnsureFoundryAgent(
            agentName: TestConfiguration.FoundryAgentName,
            description: "Agente principal gobernado del taller de Microsoft Agent Framework",
            instructions:
                "Eres un asistente especializado en Azure, Gobernanza de IA y Microsoft Foundry Agent Service. " +
                "Responde siempre en español de forma clara y concisa (máximo 2-3 oraciones).");
    }

    /// <summary>
    /// Paso 1 del laboratorio: Crea/asegura en Microsoft Foundry Agent Service el comité de agentes
    /// gobernados que se mandarán a llamar y orquestarán sin recrearlos.
    /// </summary>
    private static (ProjectsAgentVersion Investigador, ProjectsAgentVersion Redactor, ProjectsAgentVersion Revisor)
        EnsureLabGovernanceCommitteeCreatedInFoundry()
    {
        var inv = TestConfiguration.EnsureFoundryAgent(
            agentName: InvestigadorAgentName,
            description: "Especialista en arquitectura técnica de Microsoft Foundry y Agent Service",
            instructions:
                "Eres un arquitecto especialista en Microsoft Foundry Agent Service. " +
                "Extrae 3 puntos técnicos clave sobre el tema solicitado en español (máximo 3 oraciones).");

        var red = TestConfiguration.EnsureFoundryAgent(
            agentName: RedactorAgentName,
            description: "Redactor ejecutivo de propuestas de IA empresarial",
            instructions:
                "Eres un redactor ejecutivo de Microsoft. Sintetiza los puntos recibidos en una propuesta " +
                "ejecutiva persuasiva de 2-3 oraciones en español enfocada en valor de negocio y gobernanza.");

        var rev = TestConfiguration.EnsureFoundryAgent(
            agentName: RevisorGobernanzaAgentName,
            description: "Auditor de Gobernanza de IA, seguridad RBAC y cumplimiento responsable",
            instructions:
                "Eres un oficial de Gobernanza de IA (Responsible AI & Security). Evalúa el tema indicando " +
                "controles de versionado, RBAC (Entra ID) y trazabilidad en Microsoft Foundry en 2-3 oraciones en español.");

        return (inv, red, rev);
    }

    // ---------- Pruebas ----------

    /// <summary>
    /// 1️⃣ Inferencia directa con AIProjectClient.AsAIAgent(model, ...).
    /// Las instrucciones viven en el código local, pero la inferencia corre contra el proyecto de Foundry.
    /// </summary>
    [Fact]
    public async Task Should_Run_Direct_Inference_With_Foundry_Client()
    {
        AIProjectClient projectClient = TestConfiguration.CreateFoundryProjectClient();

        _output.WriteLine($"📌 Endpoint: {TestConfiguration.EndpointProject}");
        _output.WriteLine($"📌 Modelo:   {TestConfiguration.DeploymentName}");

        AIAgent agent = projectClient.AsAIAgent(
            model: TestConfiguration.DeploymentName,
            name: "AgenteFoundry",
            instructions: "Eres un asistente experto en Azure. Responde siempre en español y de forma concisa (máximo 2 oraciones).");

        AgentSession session = await agent.CreateSessionAsync();
        AgentResponse response = await agent.RunAsync("¿Qué es Microsoft Foundry y para qué sirve?", session);

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"🤖 [{agent.Name}]: {response.Text}");
    }

    /// <summary>
    /// 1.1️⃣ Agente de Foundry con herramientas integradas del servicio (Code Interpreter + Web Search).
    /// </summary>
    [Fact]
    public async Task Should_Use_Foundry_BuiltIn_Tools()
    {
        AIProjectClient projectClient = TestConfiguration.CreateFoundryProjectClient();

        AITool codeInterpreterTool = FoundryAITool.CreateCodeInterpreterTool(
            new CodeInterpreterToolContainer(
                CodeInterpreterToolContainerConfiguration.CreateAutomaticContainerConfiguration()));
        AITool webSearchTool = FoundryAITool.CreateWebSearchTool();

        AIAgent agentConTools = projectClient.AsAIAgent(
            model: TestConfiguration.DeploymentName,
            name: "AgenteConTools",
            instructions:
                "Eres un asistente de investigación. Usa el intérprete de código o búsqueda web " +
                "para responder cálculos de fechas cuando sea necesario. Responde en español en una oración.",
            tools: [codeInterpreterTool, webSearchTool]);

        AgentSession session = await agentConTools.CreateSessionAsync();
        AgentResponse response = await agentConTools.RunAsync("¿Cuántos días tiene un año bisiesto como 2028?", session);

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"🤖 [{agentConTools.Name}]: {response.Text}");
    }

    /// <summary>
    /// 1.2️⃣ Agente de Foundry combinado con tools locales (funciones C# en este proceso).
    /// </summary>
    [Fact]
    public async Task Should_Use_Foundry_Agent_With_Local_Function_Tools()
    {
        AIProjectClient projectClient = TestConfiguration.CreateFoundryProjectClient();
        AIFunction climaTool = AIFunctionFactory.Create(ObtenerClima);

        AIAgent agentMixto = projectClient.AsAIAgent(
            model: TestConfiguration.DeploymentName,
            name: "AgenteMixto",
            instructions: "Eres un asistente que ayuda con información del clima. Usa la herramienta ObtenerClima y responde en español.",
            tools: [climaTool]);

        AgentSession session = await agentMixto.CreateSessionAsync();
        AgentResponse response = await agentMixto.RunAsync("¿Cómo está el clima en Madrid?", session);

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"🤖 [{agentMixto.Name}]: {response.Text}");
    }

    /// <summary>
    /// 2️⃣ y 2.1️⃣ Gobernanza de IA: Crear el agente en el mismo laboratorio en Foundry Agent Service
    /// y después mandarlo a llamar por nombre SIN volverlo a crear, comprobando que el ID y la versión
    /// recuperados desde Foundry coinciden exactamente con el agente registrado.
    /// </summary>
    [Fact]
    public async Task Should_Create_And_Run_Versioned_Foundry_Agent()
    {
        // Paso 1: Crear / asegurar el agente en Foundry Agent Service dentro del laboratorio
        ProjectsAgentVersion createdVersion = EnsureLabMainAgentCreatedInFoundry();
        _output.WriteLine($"🏛️ [Paso 1 · Creado en Foundry Agent Service]: '{createdVersion.Name}' v{createdVersion.Version} (id={createdVersion.Id})");

        // Paso 2: Mandar a llamar al agente YA existente en Foundry SIN volverlo a crear
        ProjectsAgentRecord fetchedRecord = TestConfiguration.GetExistingFoundryAgentRecord(TestConfiguration.FoundryAgentName);
        ProjectsAgentVersion fetchedVersion = fetchedRecord.GetLatestVersion();
        FoundryAgent foundryAgent = TestConfiguration.GetExistingFoundryAgent(TestConfiguration.FoundryAgentName);

        // Aseguramos que estamos llamando exactamente al agente existente y no se creó una versión nueva
        Assert.Equal(createdVersion.Name, fetchedRecord.Name);
        Assert.Equal(createdVersion.Version, fetchedVersion.Version);

        _output.WriteLine($"📥 [Paso 2 · Recuperado sin recrear]: '{foundryAgent.Name}' v{fetchedVersion.Version}");

        AgentSession session = await foundryAgent.CreateSessionAsync();
        AgentResponse response = await foundryAgent.RunAsync(
            "¿Por qué Microsoft Foundry Agent Service es clave para la gobernanza de IA empresarial?",
            session);

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"\n🤖 [{foundryAgent.Name} v{fetchedVersion.Version}]: {response.Text}");
    }

    /// <summary>
    /// 2.2️⃣ Conversación multi-turno con sesiones sobre el agente gobernado en Foundry
    /// (recuperado con GetExistingFoundryAgent sin volverlo a crear).
    /// </summary>
    [Fact]
    public async Task Should_Maintain_Multi_Turn_Session_With_Foundry_Agent()
    {
        ProjectsAgentVersion createdVersion = EnsureLabMainAgentCreatedInFoundry();

        // Mandamos a llamar al agente ya registrado en Foundry sin recrearlo
        FoundryAgent foundryAgent = TestConfiguration.GetExistingFoundryAgent(TestConfiguration.FoundryAgentName);
        ProjectsAgentRecord recordAfter = TestConfiguration.GetExistingFoundryAgentRecord(TestConfiguration.FoundryAgentName);
        Assert.Equal(createdVersion.Version, recordAfter.GetLatestVersion().Version);

        AgentSession session = await foundryAgent.CreateSessionAsync();

        string[] preguntas =
        [
            "¿Qué es un Prompt Agent gobernado en Foundry Agent Service?",
            "¿Y cuál es la diferencia con un Hosted Agent?",
            "Dame un ejemplo práctico de cuándo usar cada uno en una empresa."
        ];

        foreach (string pregunta in preguntas)
        {
            _output.WriteLine($"👤 Usuario: {pregunta}");
            AgentResponse response = await foundryAgent.RunAsync(pregunta, session);
            Assert.False(string.IsNullOrWhiteSpace(response.Text));

            string preview = response.Text!.Length > 200 ? response.Text[..200] + "..." : response.Text;
            _output.WriteLine($"🤖 [{foundryAgent.Name}]: {preview}\n");
        }

        _output.WriteLine("✅ Conversación multi-turno con FoundryAgent existente completada.");
    }

    /// <summary>
    /// 3️⃣ Comparación lado a lado: Inferencia directa (instrucciones en código) vs FoundryAgent
    /// gobernado en Foundry Agent Service (mandado a llamar sin recrearlo).
    /// </summary>
    [Fact]
    public async Task Should_Compare_Direct_Foundry_Client_And_Managed_Foundry_Agent()
    {
        AIProjectClient projectClient = TestConfiguration.CreateFoundryProjectClient();
        ProjectsAgentVersion createdVersion = EnsureLabMainAgentCreatedInFoundry();
        const string pregunta = "Explica en una oración qué aporta la gobernanza de agentes en Microsoft Foundry.";

        // Patrón 1: Inferencia directa (instrucciones en código)
        AIAgent agenteLocal = projectClient.AsAIAgent(
            model: TestConfiguration.DeploymentName,
            name: "AgenteLocal",
            instructions: "Eres un profesor universitario. Responde de forma académica y en español en una oración.");

        AgentSession s1 = await agenteLocal.CreateSessionAsync();
        AgentResponse r1 = await agenteLocal.RunAsync(pregunta, s1);

        // Patrón 2: Agente gobernado en Foundry Agent Service (recuperado sin volver a crearlo)
        FoundryAgent foundryAgent = TestConfiguration.GetExistingFoundryAgent(TestConfiguration.FoundryAgentName);
        Assert.Equal(createdVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(TestConfiguration.FoundryAgentName).GetLatestVersion().Version);

        AgentSession s2 = await foundryAgent.CreateSessionAsync();
        AgentResponse r2 = await foundryAgent.RunAsync(pregunta, s2);

        Assert.False(string.IsNullOrWhiteSpace(r1.Text));
        Assert.False(string.IsNullOrWhiteSpace(r2.Text));

        _output.WriteLine("📊 Comparación lado a lado:\n");
        _output.WriteLine($"🔧 Inferencia directa (local):\n   {r1.Text}\n");
        _output.WriteLine($"☁️  FoundryAgent (gobernado en Agent Service v{createdVersion.Version}):\n   {r2.Text}");
    }

    /// <summary>
    /// 4️⃣ Orquestación Secuencial (Sequential) de agentes gobernados en Microsoft Foundry Agent Service:
    /// Primero se aseguran en el laboratorio (foundry-investigador y foundry-redactor), luego se mandan a llamar
    /// desde Foundry sin recrearlos y se conectan en un pipeline secuencial con AgentWorkflowBuilder.BuildSequential.
    /// </summary>
    [Fact]
    public async Task Should_Orchestrate_Sequential_Foundry_Agents_Without_Recreating()
    {
        // Paso 1: Asegurar que los agentes existan en Foundry Agent Service dentro de este laboratorio
        var (invVersion, redVersion, _) = EnsureLabGovernanceCommitteeCreatedInFoundry();
        _output.WriteLine($"🏛️ Agentes en Foundry Agent Service: {invVersion.Name} (v{invVersion.Version}), {redVersion.Name} (v{redVersion.Version})");

        // Paso 2: Mandar a llamar a esos agentes desde Foundry SIN volverlos a crear
        FoundryAgent investigador = TestConfiguration.GetExistingFoundryAgent(InvestigadorAgentName);
        FoundryAgent redactor = TestConfiguration.GetExistingFoundryAgent(RedactorAgentName);

        Assert.Equal(invVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(InvestigadorAgentName).GetLatestVersion().Version);
        Assert.Equal(redVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(RedactorAgentName).GetLatestVersion().Version);

        // Paso 3: Orquestar los agentes gobernados de Foundry en un pipeline secuencial
        Workflow workflow = AgentWorkflowBuilder.BuildSequential(investigador, redactor);

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Diseña una estrategia de adopción de agentes de IA con control de versiones y RBAC en banca.")
        };

        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        var byAuthor = new Dictionary<string, StringBuilder>();
        await foreach (WorkflowEvent evt in run.WatchStreamAsync())
        {
            if (evt is AgentResponseUpdateEvent updateEvt)
            {
                if (!string.IsNullOrEmpty(updateEvt.Update?.Text))
                {
                    string author = updateEvt.Update.AuthorName ?? updateEvt.ExecutorId;
                    if (!byAuthor.TryGetValue(author, out var sb))
                    {
                        sb = new StringBuilder();
                        byAuthor[author] = sb;
                    }
                    sb.Append(updateEvt.Update.Text);
                }
            }
            else if (evt is WorkflowOutputEvent)
            {
                break;
            }
        }

        Assert.True(byAuthor.Count >= 2, $"Debieron participar ambos agentes gobernados de Foundry, participaron {byAuthor.Count}.");
        foreach (var (author, text) in byAuthor)
        {
            _output.WriteLine($"\n🤖 [{author} (Foundry Agent Service)]:\n{text}");
        }

        _output.WriteLine("\n✅ Orquestación secuencial con agentes de Foundry Agent Service (sin recrearlos) completada.");
    }

    /// <summary>
    /// 5️⃣ Orquestación Concurrente (Comité de Gobernanza) con agentes gobernados en Microsoft Foundry Agent Service:
    /// Los 3 agentes registrados en Foundry (investigador, redactor y revisor de gobernanza) se recuperan
    /// sin volverlos a crear y evalúan en paralelo una propuesta empresarial con AgentWorkflowBuilder.BuildConcurrent.
    /// </summary>
    [Fact]
    public async Task Should_Orchestrate_Concurrent_Governance_Committee_With_Foundry_Agents()
    {
        // Paso 1: Asegurar que los 3 agentes del comité existan en Foundry Agent Service
        var (invVersion, redVersion, revVersion) = EnsureLabGovernanceCommitteeCreatedInFoundry();

        // Paso 2: Mandar a llamar a los 3 agentes existentes desde Foundry SIN volverlos a crear
        FoundryAgent investigador = TestConfiguration.GetExistingFoundryAgent(InvestigadorAgentName);
        FoundryAgent redactor = TestConfiguration.GetExistingFoundryAgent(RedactorAgentName);
        FoundryAgent revisorGob = TestConfiguration.GetExistingFoundryAgent(RevisorGobernanzaAgentName);

        Assert.Equal(invVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(InvestigadorAgentName).GetLatestVersion().Version);
        Assert.Equal(redVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(RedactorAgentName).GetLatestVersion().Version);
        Assert.Equal(revVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(RevisorGobernanzaAgentName).GetLatestVersion().Version);

        // Paso 3: Orquestar en paralelo (Fan-Out / Fan-In) a los 3 agentes de Foundry Agent Service
        Workflow workflow = AgentWorkflowBuilder.BuildConcurrent([investigador, redactor, revisorGob]);

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Evaluar el despliegue de un asistente financiero multi-agente en producción sobre Microsoft Foundry.")
        };

        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        List<ChatMessage>? finalMessages = null;
        await foreach (WorkflowEvent evt in run.WatchStreamAsync())
        {
            if (evt is AgentResponseUpdateEvent or AgentResponseEvent)
            {
                continue;
            }
            if (evt is WorkflowOutputEvent outputEvt)
            {
                var msgs = outputEvt.As<List<ChatMessage>>();
                if (msgs is not null)
                {
                    finalMessages = msgs;
                }
            }
        }

        Assert.NotNull(finalMessages);
        var assistantMessages = finalMessages!
            .Where(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text))
            .ToList();

        Assert.Equal(3, assistantMessages.Count);

        _output.WriteLine("🏛️ ===== Comité de Gobernanza en Microsoft Foundry Agent Service =====");
        foreach (var msg in assistantMessages)
        {
            _output.WriteLine($"\n🤖 [{msg.AuthorName}]:\n{msg.Text}");
        }

        _output.WriteLine("\n✅ Comité concurrente de 3 agentes gobernados en Foundry completado sin recrear agentes.");
    }
}

