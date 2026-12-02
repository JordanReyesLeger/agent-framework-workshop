using System.ComponentModel;
using AgentFrameworkTests.Helpers;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using Microsoft.Extensions.AI;
using OpenAI.Responses;
using Xunit;
using Xunit.Abstractions;

#pragma warning disable OPENAI001 // Responses / Foundry tool APIs are experimental in this SDK.

namespace AgentFrameworkTests.Tests;

/// <summary>
/// Módulo 09: Introducción a Microsoft Foundry Agent Service y Gobernanza de IA.
/// Este módulo es el puente entre los fundamentos de un agente individual (Módulos 00→08)
/// y las orquestaciones multi-agente (Módulos 10→18):
/// 1. Inferencia directa con AIProjectClient.AsAIAgent(model, ...) y herramientas hospedadas/locales
/// 2. Cómo crear/registrar agentes versionados con razonamiento (gpt-5.4) en Foundry Agent Service en el mismo laboratorio
/// 3. Ejemplos sencillos de cómo mandar a llamar a esos agentes existentes desde Foundry SIN volverlos a crear
/// 4. Sesiones multi-turno y comparación entre inferencia directa y agentes gobernados en Agent Service
/// </summary>
public class _09_FoundryAgents
{
    private readonly ITestOutputHelper _output;

    private const string ArquitectoFoundryAgentName = "foundry-arquitecto-ia";

    public _09_FoundryAgents(ITestOutputHelper output)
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
    /// Paso 1 del laboratorio: Crea/asegura un segundo agente especialista en Microsoft Foundry Agent Service.
    /// </summary>
    private static ProjectsAgentVersion EnsureLabArchitectAgentCreatedInFoundry()
    {
        return TestConfiguration.EnsureFoundryAgent(
            agentName: ArquitectoFoundryAgentName,
            description: "Arquitecto de soluciones de IA gobernado en Microsoft Foundry Agent Service",
            instructions:
                "Eres un Arquitecto de Soluciones de IA en Microsoft. " +
                "Recomienda buenas prácticas de gobernanza, seguridad RBAC y versionado de agentes en español en 2 oraciones.");
    }

    // ---------- Pruebas ----------

    /// <summary>
    /// 1️⃣ Inferencia directa con AIProjectClient.AsAIAgent(model, ...).
    /// Llamada directa con RunAsync(prompt) sin necesidad de crear ni pasar un AgentSession manual.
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

        // No necesitamos crear una sesión manual: RunAsync usa la sesión por defecto automáticamente
        AgentResponse response = await agent.RunAsync("¿Qué es Microsoft Foundry y para qué sirve?");

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"🤖 [{agent.Name}]: {response.Text}");
    }

    /// <summary>
    /// 1.1️⃣ Agente de Foundry con herramientas integradas del servicio (Code Interpreter + Web Search)
    /// usando la sesión por defecto (sin CreateSessionAsync manual).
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

        AgentResponse response = await agentConTools.RunAsync("¿Cuántos días tiene un año bisiesto como 2028?");

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"🤖 [{agentConTools.Name}]: {response.Text}");
    }

    /// <summary>
    /// 1.2️⃣ Agente de Foundry combinado con tools locales (funciones C# en este proceso)
    /// usando la sesión por defecto.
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

        AgentResponse response = await agentMixto.RunAsync("¿Cómo está el clima en Madrid?");

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"🤖 [{agentMixto.Name}]: {response.Text}");
    }

    /// <summary>
    /// 2️⃣ Ejemplo sencillo 1 (Gobernanza en Agent Service):
    /// Crear el agente en el mismo laboratorio en Foundry Agent Service y después mandarlo a llamar
    /// por nombre SIN volverlo a crear y SIN preocuparnos por instanciar una sesión manual.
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

        // Llamada directa usando la sesión por defecto de FoundryAgent (sin CreateSessionAsync manual)
        AgentResponse response = await foundryAgent.RunAsync(
            "¿Por qué Microsoft Foundry Agent Service es clave para la gobernanza de IA empresarial?");

        Assert.NotNull(response);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"\n🤖 [{foundryAgent.Name} v{fetchedVersion.Version}]: {response.Text}");
    }

    /// <summary>
    /// 2.1️⃣ Ejemplo sencillo 2 (Llamar a un segundo agente especialista en Foundry sin recrearlo ni crear sesiones manuales):
    /// Registra un agente especialista (foundry-arquitecto-ia) en el laboratorio y luego lo manda a llamar
    /// dos veces seguidas recuperándolo desde Foundry Agent Service sin crear versiones nuevas ni sesiones manuales.
    /// </summary>
    [Fact]
    public async Task Should_Call_Second_Specialist_Agent_In_Foundry_Without_Recreating()
    {
        // Paso 1: Asegurar el agente especialista en el laboratorio
        ProjectsAgentVersion createdVersion = EnsureLabArchitectAgentCreatedInFoundry();
        _output.WriteLine($"🏛️ [Paso 1 · Especialista en Foundry]: '{createdVersion.Name}' v{createdVersion.Version}");

        // Paso 2: Primera llamada recuperándolo de Foundry sin volverlo a crear (usando su sesión por defecto)
        FoundryAgent call1Agent = TestConfiguration.GetExistingFoundryAgent(ArquitectoFoundryAgentName);
        AgentResponse resp1 = await call1Agent.RunAsync("¿Qué ventaja tiene versionar un agente en Foundry?");

        // Paso 3: Segunda llamada independiente recuperándolo de nuevo desde Foundry sin volverlo a crear
        FoundryAgent call2Agent = TestConfiguration.GetExistingFoundryAgent(ArquitectoFoundryAgentName);
        ProjectsAgentRecord recordAfter = TestConfiguration.GetExistingFoundryAgentRecord(ArquitectoFoundryAgentName);
        Assert.Equal(createdVersion.Version, recordAfter.GetLatestVersion().Version);

        AgentResponse resp2 = await call2Agent.RunAsync("¿Qué rol RBAC necesita un desarrollador para usar Foundry Agent Service?");

        Assert.False(string.IsNullOrWhiteSpace(resp1.Text));
        Assert.False(string.IsNullOrWhiteSpace(resp2.Text));

        _output.WriteLine($"\n🤖 [Llamada 1 → {call1Agent.Name} v{createdVersion.Version}]: {resp1.Text}");
        _output.WriteLine($"\n🤖 [Llamada 2 → {call2Agent.Name} v{createdVersion.Version} (sin recrear)]: {resp2.Text}");
    }

    /// <summary>
    /// 2.2️⃣ Conversación multi-turno usando la sesión por defecto que trae el agente de Foundry
    /// (sin llamar a CreateSessionAsync ni pasar ningún objeto AgentSession).
    /// </summary>
    [Fact]
    public async Task Should_Maintain_Multi_Turn_Session_With_Foundry_Agent()
    {
        ProjectsAgentVersion createdVersion = EnsureLabMainAgentCreatedInFoundry();

        // Mandamos a llamar al agente ya registrado en Foundry sin recrearlo
        FoundryAgent foundryAgent = TestConfiguration.GetExistingFoundryAgent(TestConfiguration.FoundryAgentName);
        ProjectsAgentRecord recordAfter = TestConfiguration.GetExistingFoundryAgentRecord(TestConfiguration.FoundryAgentName);
        Assert.Equal(createdVersion.Version, recordAfter.GetLatestVersion().Version);

        // ¡Sin CreateSessionAsync()! Llamamos directamente a foundryAgent.RunAsync(pregunta)
        // y la sesión por defecto en el servidor de Foundry mantiene todo el contexto entre turnos.
        string[] preguntas =
        [
            "Hola, nuestro proyecto interno se llama 'Fenix-2026'. ¿Qué es un Prompt Agent gobernado en Foundry Agent Service?",
            "¿Y cuál es la diferencia con un Hosted Agent?",
            "Recuérdame cómo se llama nuestro proyecto interno que te dije en el primer mensaje y dame un consejo final."
        ];

        string ultimaRespuesta = string.Empty;

        foreach (string pregunta in preguntas)
        {
            _output.WriteLine($"👤 Usuario: {pregunta}");
            AgentResponse response = await foundryAgent.RunAsync(pregunta);
            Assert.False(string.IsNullOrWhiteSpace(response.Text));
            ultimaRespuesta = response.Text!;

            string preview = ultimaRespuesta.Length > 200 ? ultimaRespuesta[..200] + "..." : ultimaRespuesta;
            _output.WriteLine($"🤖 [{foundryAgent.Name}]: {preview}\n");
        }

        Assert.Contains("Fenix", ultimaRespuesta.Replace("é", "e"), StringComparison.OrdinalIgnoreCase);
        _output.WriteLine("✅ Conversación multi-turno completada usando la sesión por defecto de Foundry (sin instanciar AgentSession).");
    }

    /// <summary>
    /// 3️⃣ Comparación lado a lado: Inferencia directa vs FoundryAgent gobernado en Foundry Agent Service
    /// (ambos invocados directamente sin administrar sesiones manuales).
    /// </summary>
    [Fact]
    public async Task Should_Compare_Direct_Foundry_Client_And_Managed_Foundry_Agent()
    {
        AIProjectClient projectClient = TestConfiguration.CreateFoundryProjectClient();
        ProjectsAgentVersion createdVersion = EnsureLabMainAgentCreatedInFoundry();
        const string pregunta = "Explica en una oración qué aporta la gobernanza de agentes en Microsoft Foundry.";

        // Patrón 1: Inferencia directa (instrucciones en código, sin sesión manual)
        AIAgent agenteLocal = projectClient.AsAIAgent(
            model: TestConfiguration.DeploymentName,
            name: "AgenteLocal",
            instructions: "Eres un profesor universitario. Responde de forma académica y en español en una oración.");

        AgentResponse r1 = await agenteLocal.RunAsync(pregunta);

        // Patrón 2: Agente gobernado en Foundry Agent Service (recuperado sin recrear y sin sesión manual)
        FoundryAgent foundryAgent = TestConfiguration.GetExistingFoundryAgent(TestConfiguration.FoundryAgentName);
        Assert.Equal(createdVersion.Version, TestConfiguration.GetExistingFoundryAgentRecord(TestConfiguration.FoundryAgentName).GetLatestVersion().Version);

        AgentResponse r2 = await foundryAgent.RunAsync(pregunta);

        Assert.False(string.IsNullOrWhiteSpace(r1.Text));
        Assert.False(string.IsNullOrWhiteSpace(r2.Text));

        _output.WriteLine("📊 Comparación lado a lado:\n");
        _output.WriteLine($"🔧 Inferencia directa (local):\n   {r1.Text}\n");
        _output.WriteLine($"☁️  FoundryAgent (gobernado en Agent Service v{createdVersion.Version}):\n   {r2.Text}");
    }
}

