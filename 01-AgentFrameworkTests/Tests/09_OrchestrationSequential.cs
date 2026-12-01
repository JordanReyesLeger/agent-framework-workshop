using System.ComponentModel;
using System.Text;
using AgentFrameworkTests.Helpers;
using Azure.AI.Projects.Agents;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Xunit;
using Xunit.Abstractions;

namespace AgentFrameworkTests.Tests;

/// <summary>
/// Módulo 09: Orchestration — Sequential (con Agentes Gobernados en Microsoft Foundry Agent Service).
/// Demuestra el patrón de orquestación secuencial donde los agentes primero se crean/aseguran
/// en Microsoft Foundry Agent Service dentro del mismo laboratorio y después se mandan a llamar
/// (GetExistingFoundryAgent) sin volverlos a crear para ejecutarlos uno tras otro en un pipeline.
///
/// Escenario: Crear un anuncio publicitario para un producto (analista → writer → editor)
/// y cadena de traducción (español → inglés → francés).
/// </summary>
public class _09_OrchestrationSequential
{
    private readonly ITestOutputHelper _output;

    private const string AnalistaAgentName = "analista";
    private const string WriterAgentName = "writer";
    private const string EditorAgentName = "editor";
    private const string TraductorInglesAgentName = "traductor-ingles";
    private const string TraductorFrancesAgentName = "traductor-frances";
    private const string WriterHitlAgentName = "writer-hitl";

    public _09_OrchestrationSequential(ITestOutputHelper output)
    {
        _output = output;
    }

    [Description("Envía el borrador publicitario a revisión humana antes de pasarlo al editor.")]
    private static string SubmitDraftForReview(
        [Description("El borrador del anuncio publicitario")] string draft)
        => $"Borrador aprobado para edición: {draft}";

    /// <summary>
    /// Paso 1 del laboratorio: Crea/asegura una sola vez los agentes en Microsoft Foundry Agent Service.
    /// Si ya fueron creados en este laboratorio, reutiliza la versión existente sin recrearlos.
    /// </summary>
    private static (ProjectsAgentVersion Analista, ProjectsAgentVersion Writer, ProjectsAgentVersion Editor)
        EnsureLabSequentialAgentsInFoundry()
    {
        var analistaVer = TestConfiguration.EnsureFoundryAgent(
            agentName: AnalistaAgentName,
            description: "Analista de producto gobernado en Foundry Agent Service",
            instructions:
                "Eres un analista de producto. Cuando recibes la descripción de un producto, " +
                "extrae los elementos clave en este formato:\n" +
                "- Producto: ...\n" +
                "- Material: ...\n" +
                "- Tamaño/Capacidad: ...\n" +
                "- Público objetivo: ...\n" +
                "- Beneficios principales: ...\n" +
                "- Diferenciador: ...\n" +
                "Sé conciso. Solo lista los elementos, sin texto extra.");

        var writerVer = TestConfiguration.EnsureFoundryAgent(
            agentName: WriterAgentName,
            description: "Redactor publicitario gobernado en Foundry Agent Service",
            instructions:
                "Eres un redactor publicitario. Recibes una lista de elementos clave de un producto. " +
                "Escribe un texto publicitario corto (3-4 oraciones) que destaque los beneficios principales. " +
                "Tono: moderno, directo, aspiracional.");

        var editorVer = TestConfiguration.EnsureFoundryAgent(
            agentName: EditorAgentName,
            description: "Editor publicitario senior gobernado en Foundry Agent Service",
            instructions:
                "Eres un editor publicitario senior. Recibes un texto publicitario y lo mejoras:\n" +
                "- Hazlo más impactante y memorable\n" +
                "- Asegúrate de que sea claro y fluido\n" +
                "- Agrega un call-to-action al final\n" +
                "Devuelve SOLO el texto publicitario mejorado, nada más.");

        return (analistaVer, writerVer, editorVer);
    }

    /// <summary>
    /// Paso 2 del laboratorio: Manda a llamar a los agentes YA existentes en Microsoft Foundry Agent Service
    /// sin volverlos a crear.
    /// </summary>
    private static FoundryAgent GetExistingAnalista()
    {
        var (expectedVer, _, _) = EnsureLabSequentialAgentsInFoundry();
        var record = TestConfiguration.GetExistingFoundryAgentRecord(AnalistaAgentName);
        Assert.Equal(expectedVer.Version, record.GetLatestVersion().Version);
        return TestConfiguration.GetExistingFoundryAgent(AnalistaAgentName);
    }

    private static FoundryAgent GetExistingWriter()
    {
        var (_, expectedVer, _) = EnsureLabSequentialAgentsInFoundry();
        var record = TestConfiguration.GetExistingFoundryAgentRecord(WriterAgentName);
        Assert.Equal(expectedVer.Version, record.GetLatestVersion().Version);
        return TestConfiguration.GetExistingFoundryAgent(WriterAgentName);
    }

    private static FoundryAgent GetExistingEditor()
    {
        var (_, _, expectedVer) = EnsureLabSequentialAgentsInFoundry();
        var record = TestConfiguration.GetExistingFoundryAgentRecord(EditorAgentName);
        Assert.Equal(expectedVer.Version, record.GetLatestVersion().Version);
        return TestConfiguration.GetExistingFoundryAgent(EditorAgentName);
    }

    /// <summary>
    /// 1️⃣ Pipeline básico con agentes de Foundry Agent Service: analista → writer.
    /// Primero se aseguran en el laboratorio y luego se mandan a llamar desde Foundry sin recrearlos.
    /// </summary>
    [Fact]
    public async Task Should_Run_Basic_Sequential_Pipeline_Analista_To_Writer()
    {
        AIAgent analista = GetExistingAnalista();
        AIAgent writer = GetExistingWriter();
        _output.WriteLine($"📥 Agentes recuperados de Foundry Agent Service (sin recrear): '{analista.Name}' ({analista.Id}), '{writer.Name}' ({writer.Id})");

        Workflow workflow = AgentWorkflowBuilder.BuildSequential(analista, writer);

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Botella de 500ml de metal, doble pared, mantiene bebidas frías 24h y calientes 12h.")
        };

        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        List<ChatMessage>? conversation = null;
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
                    conversation = msgs;
                }
            }
        }

        Assert.NotNull(conversation);
        Assert.True(conversation!.Count >= 2, "La conversación debe incluir las respuestas de los agentes.");

        foreach (var msg in conversation.Where(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text)))
        {
            var author = msg.AuthorName ?? "assistant";
            var emoji = author == "analista" ? "🔍" : "✏️";
            _output.WriteLine($"{emoji} [{author}]:\n{msg.Text}\n");
        }

        _output.WriteLine("✅ Pipeline básico analista → writer completado.");
    }

    /// <summary>
    /// 2️⃣ Pipeline completo con streaming usando agentes gobernados de Foundry: analista → writer → editor.
    /// Muestra en tiempo real los tokens de cada agente de Foundry Agent Service conforme toman su turno.
    /// </summary>
    [Fact]
    public async Task Should_Stream_Three_Agent_Sequential_Pipeline_Analista_Writer_Editor()
    {
        AIAgent analista = GetExistingAnalista();
        AIAgent writer = GetExistingWriter();
        AIAgent editor = GetExistingEditor();

        Workflow workflow = AgentWorkflowBuilder.BuildSequential(analista, writer, editor);

        string producto = "Mochila urbana con panel solar integrado, carga tu celular mientras caminas, resistente al agua, 25 litros.";
        _output.WriteLine($"📦 PRODUCTO: {producto}");
        _output.WriteLine(new string('=', 60));

        var input = new List<ChatMessage> { new(ChatRole.User, producto) };
        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        var byAuthor = new Dictionary<string, StringBuilder>();
        string? lastAuthor = null;

        await foreach (WorkflowEvent evt in run.WatchStreamAsync())
        {
            if (evt is AgentResponseUpdateEvent updateEvt && updateEvt.Update is not null)
            {
                string author = updateEvt.Update.AuthorName ?? updateEvt.ExecutorId;
                if (!byAuthor.TryGetValue(author, out var sb))
                {
                    sb = new StringBuilder();
                    byAuthor[author] = sb;
                }

                if (!string.IsNullOrEmpty(updateEvt.Update.Text))
                {
                    sb.Append(updateEvt.Update.Text);
                }

                lastAuthor = author;
            }
            else if (evt is WorkflowOutputEvent)
            {
                break;
            }
        }

        var emojis = new Dictionary<string, string>
        {
            ["analista"] = "🔍",
            ["writer"] = "✏️",
            ["editor"] = "✨"
        };

        foreach (var (author, text) in byAuthor)
        {
            string emoji = emojis.GetValueOrDefault(author, "📝");
            _output.WriteLine($"\n{emoji} [{author}]:\n{text}");
        }

        Assert.True(byAuthor.Count >= 3, $"Se esperaban respuestas de los 3 agentes, se obtuvieron {byAuthor.Count}.");
        _output.WriteLine("\n✅ Analista extrajo elementos → Writer creó el anuncio → Editor lo pulió.");
    }

    /// <summary>
    /// 3️⃣ Cada agente de Foundry Agent Service solo ve la respuesta del agente inmediatamente anterior (chain_only_agent_responses).
    /// Cadena de traducción: Español → Inglés → Francés.
    /// </summary>
    [Fact]
    public async Task Should_Chain_Only_Agent_Responses_In_Translation_Pipeline()
    {
        // Paso 1: Asegurar que los traductores existan en Foundry Agent Service en el mismo laboratorio
        var verIngles = TestConfiguration.EnsureFoundryAgent(
            agentName: TraductorInglesAgentName,
            description: "Traductor al inglés gobernado en Foundry Agent Service",
            instructions: "Traduce el texto al inglés. Responde SOLO con la traducción.");

        var verFrances = TestConfiguration.EnsureFoundryAgent(
            agentName: TraductorFrancesAgentName,
            description: "Traductor al francés gobernado en Foundry Agent Service",
            instructions: "Traduce el texto al francés. Responde SOLO con la traducción.");

        // Paso 2: Mandarlos a llamar desde Foundry Agent Service sin volverlos a crear
        Assert.Equal(verIngles.Version, TestConfiguration.GetExistingFoundryAgentRecord(TraductorInglesAgentName).GetLatestVersion().Version);
        Assert.Equal(verFrances.Version, TestConfiguration.GetExistingFoundryAgentRecord(TraductorFrancesAgentName).GetLatestVersion().Version);

        AIAgent traductorIngles = TestConfiguration.GetExistingFoundryAgent(TraductorInglesAgentName);
        AIAgent traductorFrances = TestConfiguration.GetExistingFoundryAgent(TraductorFrancesAgentName);

        // ForwardIncomingMessages = false hace que cada nodo solo envíe su propia respuesta
        // al siguiente agente, sin arrastrar el mensaje original en español.
        var hostOptions = new AIAgentHostOptions
        {
            ReassignOtherAgentsAsUsers = true,
            ForwardIncomingMessages = false
        };

        ExecutorBinding inglesNode = traductorIngles.BindAsExecutor(hostOptions);
        ExecutorBinding francesNode = traductorFrances.BindAsExecutor(hostOptions);

        Workflow workflow = new WorkflowBuilder(inglesNode)
            .AddEdge(inglesNode, francesNode)
            .WithOutputFrom(francesNode)
            .Build();

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "El futuro pertenece a quienes se preparan hoy.")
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
        }

        Assert.True(byAuthor.Count >= 2, "Deben haber participado ambos traductores.");
        foreach (var (author, text) in byAuthor)
        {
            string emoji = author.Contains("ingles") ? "🇬🇧" : "🇫🇷";
            _output.WriteLine($"{emoji} [{author}]: {text}");
        }

        _output.WriteLine("\n✅ Español → Inglés → Francés (cada agente solo vio la respuesta del anterior).");
    }

    /// <summary>
    /// 4️⃣ Human-in-the-Loop — pausar el pipeline secuencial de agentes de Foundry para revisión humana antes del editor.
    /// El writer gobernado en Foundry registra el borrador con una herramienta que requiere aprobación humana;
    /// el workflow emite RequestInfoEvent, se aprueba y continúa con el editor gobernado en Foundry.
    /// </summary>
    [Fact]
    public async Task Should_Pause_Sequential_Pipeline_For_Human_In_The_Loop_Review()
    {
        AIFunction baseReviewFn = AIFunctionFactory.Create(SubmitDraftForReview);
        var reviewTool = new ApprovalRequiredAIFunction(baseReviewFn);

        // Paso 1: Asegurar el agente writer-hitl en Foundry Agent Service con la definición de la herramienta
        var verWriterHitl = TestConfiguration.EnsureFoundryAgent(
            agentName: WriterHitlAgentName,
            description: "Redactor publicitario con aprobación humana gobernado en Foundry Agent Service",
            instructions:
                "Eres un redactor publicitario. Escribe un borrador corto (2-3 oraciones) para el producto " +
                "y SIEMPRE llama a la herramienta SubmitDraftForReview con tu borrador antes de terminar.",
            tools: [baseReviewFn]);

        // Paso 2: Mandar a llamar a los 3 agentes existentes desde Foundry Agent Service sin volverlos a crear
        Assert.Equal(verWriterHitl.Version, TestConfiguration.GetExistingFoundryAgentRecord(WriterHitlAgentName).GetLatestVersion().Version);

        AIAgent analista = GetExistingAnalista();
        AIAgent writerWithReview = TestConfiguration.GetExistingFoundryAgent(WriterHitlAgentName, localTools: [reviewTool]);
        AIAgent editor = GetExistingEditor();

        Workflow workflow = AgentWorkflowBuilder.BuildSequential(analista, writerWithReview, editor);

        string producto = "Audífonos inalámbricos con cancelación de ruido activa, 40h de batería, carga rápida de 10 min para 3h de uso.";
        _output.WriteLine($"📦 PRODUCTO: {producto}");
        _output.WriteLine(new string('=', 60));

        var input = new List<ChatMessage> { new(ChatRole.User, producto) };
        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        bool pausedForHumanReview = false;
        var finalOutput = new StringBuilder();

        await foreach (WorkflowEvent evt in run.WatchStreamAsync())
        {
            if (evt is AgentResponseUpdateEvent updateEvt)
            {
                if (!string.IsNullOrEmpty(updateEvt.Update?.Text))
                {
                    finalOutput.Append(updateEvt.Update.Text);
                }
            }
            else if (evt is RequestInfoEvent requestInfo &&
                     requestInfo.Request.TryGetDataAs(out ToolApprovalRequestContent? approvalRequest) &&
                     approvalRequest is not null)
            {
                pausedForHumanReview = true;
                _output.WriteLine("\n⏸️  === PAUSA: El writer terminó su borrador. ¿Aprobamos para continuar con el editor? ===");
                _output.WriteLine("    ✅ Aprobando automáticamente para continuar...\n");

                await run.SendResponseAsync(
                    requestInfo.Request.CreateResponse(
                        approvalRequest.CreateResponse(approved: true)));
            }
        }

        Assert.True(pausedForHumanReview, "El workflow debió pausarse solicitando aprobación humana.");
        Assert.True(finalOutput.Length > 0, "El pipeline debió generar salida tras la aprobación.");

        _output.WriteLine($"📝 Salida acumulada:\n{finalOutput}");
        _output.WriteLine("\n✅ Pipeline con human-in-the-loop completado.");
    }
}
