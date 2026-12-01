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
/// Módulo 10: Orchestration — Concurrent (con Agentes Gobernados en Microsoft Foundry Agent Service).
/// Demuestra el patrón fan-out / fan-in donde múltiples agentes expertos se crean/aseguran
/// una sola vez en Microsoft Foundry Agent Service dentro del laboratorio y después se mandan
/// a llamar (GetExistingFoundryAgent) sin volverlos a crear para procesar el mismo prompt en paralelo.
/// </summary>
public class _10_OrchestrationConcurrent
{
    private readonly ITestOutputHelper _output;

    private const string ResearcherAgentName = "researcher";
    private const string MarketerAgentName = "marketer";
    private const string LegalAgentName = "legal";
    private const string SummarizerAgentName = "summarizer";

    public _10_OrchestrationConcurrent(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Paso 1 del laboratorio: Crea/asegura una sola vez los agentes expertos en Microsoft Foundry Agent Service.
    /// </summary>
    private static (ProjectsAgentVersion Researcher, ProjectsAgentVersion Marketer, ProjectsAgentVersion Legal, ProjectsAgentVersion Summarizer)
        EnsureLabConcurrentAgentsInFoundry()
    {
        var r = TestConfiguration.EnsureFoundryAgent(
            agentName: ResearcherAgentName,
            description: "Investigador experto de mercado y productos gobernado en Foundry Agent Service",
            instructions:
                "Eres un investigador experto de mercado y productos. Dado un prompt, proporciona información concisa, " +
                "información factual, oportunidades y riesgos en máximo 3 oraciones. Responde en español.");

        var m = TestConfiguration.EnsureFoundryAgent(
            agentName: MarketerAgentName,
            description: "Estratega de marketing creativo gobernado en Foundry Agent Service",
            instructions:
                "Eres un estratega de marketing creativo. Elabora propuestas de valor convincentes y " +
                "mensajes dirigidos alineados al prompt en máximo 3 oraciones. Responde en español.");

        var l = TestConfiguration.EnsureFoundryAgent(
            agentName: LegalAgentName,
            description: "Revisor de aspectos legales y cumplimiento gobernado en Foundry Agent Service",
            instructions:
                "Eres un revisor cauteloso de aspectos legales y cumplimiento. Destaca restricciones, descargos de responsabilidad, " +
                "y preocupaciones de políticas basadas en el prompt en máximo 3 oraciones. Responde en español.");

        var s = TestConfiguration.EnsureFoundryAgent(
            agentName: SummarizerAgentName,
            description: "Sintetizador ejecutivo gobernado en Foundry Agent Service",
            instructions:
                "Consolidas los resultados de múltiples expertos de dominio en un resumen cohesivo y conciso " +
                "con conclusiones claras. Mantenlo en menos de 200 palabras. Responde en español.");

        return (r, m, l, s);
    }

    /// <summary>
    /// Paso 2 del laboratorio: Manda a llamar a los 3 expertos YA existentes en Microsoft Foundry Agent Service
    /// sin volverlos a crear, verificando sus versiones registradas en el servicio.
    /// </summary>
    private static (FoundryAgent Researcher, FoundryAgent Marketer, FoundryAgent Legal) GetExistingDomainExperts()
    {
        var (rVer, mVer, lVer, _) = EnsureLabConcurrentAgentsInFoundry();

        Assert.Equal(rVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(ResearcherAgentName).GetLatestVersion().Version);
        Assert.Equal(mVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(MarketerAgentName).GetLatestVersion().Version);
        Assert.Equal(lVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(LegalAgentName).GetLatestVersion().Version);

        FoundryAgent researcher = TestConfiguration.GetExistingFoundryAgent(ResearcherAgentName);
        FoundryAgent marketer = TestConfiguration.GetExistingFoundryAgent(MarketerAgentName);
        FoundryAgent legal = TestConfiguration.GetExistingFoundryAgent(LegalAgentName);

        return (researcher, marketer, legal);
    }

    private static FoundryAgent GetExistingSummarizer()
    {
        var (_, _, _, sVer) = EnsureLabConcurrentAgentsInFoundry();
        Assert.Equal(sVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(SummarizerAgentName).GetLatestVersion().Version);
        return TestConfiguration.GetExistingFoundryAgent(SummarizerAgentName);
    }

    /// <summary>
    /// 1️⃣ Fan-out básico con 3 expertos gobernados en Foundry Agent Service (researcher, marketer, legal) ejecutándose en paralelo.
    /// </summary>
    [Fact]
    public async Task Should_Run_Concurrent_FanOut_With_Three_Experts()
    {
        var (researcher, marketer, legal) = GetExistingDomainExperts();

        Workflow workflow = AgentWorkflowBuilder.BuildConcurrent([researcher, marketer, legal]);

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Estamos lanzando una nueva bicicleta eléctrica económica para viajeros urbanos.")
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

        _output.WriteLine("===== Final Aggregated Results =====");
        foreach (var msg in assistantMessages)
        {
            string name = msg.AuthorName ?? "assistant";
            _output.WriteLine($"{new string('-', 60)}\n[{name}]:\n{msg.Text}\n");
        }

        _output.WriteLine("✅ Fan-out concurrente con 3 expertos completado.");
    }

    /// <summary>
    /// 2️⃣ Agregador custom + síntesis con agente summarizer gobernado en Foundry Agent Service.
    /// Consolida las perspectivas de los 3 expertos en un resumen ejecutivo cohesivo sin recrear agentes.
    /// </summary>
    [Fact]
    public async Task Should_Consolidate_Concurrent_Results_With_Custom_Aggregator_LLM()
    {
        var (researcher, marketer, legal) = GetExistingDomainExperts();
        AIAgent summarizerAgent = GetExistingSummarizer();

        // Agregador personalizado que combina las salidas de cada rama en un único prompt estructurado
        Workflow workflow = AgentWorkflowBuilder.BuildConcurrent(
            [researcher, marketer, legal],
            aggregator: branchResults =>
            {
                var sections = new List<string>();
                foreach (var branch in branchResults)
                {
                    var lastMsg = branch.LastOrDefault(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text));
                    if (lastMsg is not null)
                    {
                        sections.Add($"{lastMsg.AuthorName ?? "experto"}:\n{lastMsg.Text}");
                    }
                }

                string combined = string.Join("\n\n", sections);
                return [new ChatMessage(ChatRole.Assistant, combined)];
            });

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Estrategia de lanzamiento para una nueva bicicleta eléctrica")
        };

        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, input);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        string? combinedExpertsText = null;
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
                    combinedExpertsText = msgs.LastOrDefault()?.Text;
                }
            }
        }

        Assert.False(string.IsNullOrWhiteSpace(combinedExpertsText));

        // Síntesis con el agente summarizer
        AgentSession summarySession = await summarizerAgent.CreateSessionAsync();
        AgentResponse consolidated = await summarizerAgent.RunAsync(combinedExpertsText!, summarySession);

        Assert.False(string.IsNullOrWhiteSpace(consolidated.Text));
        _output.WriteLine("===== Final Consolidated Output =====\n");
        _output.WriteLine(consolidated.Text);
        _output.WriteLine("\n✅ Agregador custom + síntesis con LLM completado.");
    }

    /// <summary>
    /// 3️⃣ Streaming + intermediate outputs en ejecución concurrente con agentes de Foundry Agent Service.
    /// Muestra los fragmentos de cada experto a medida que llegan en paralelo.
    /// </summary>
    [Fact]
    public async Task Should_Stream_Concurrent_Intermediate_Outputs()
    {
        var (researcher, marketer, legal) = GetExistingDomainExperts();

        Workflow workflow = AgentWorkflowBuilder.BuildConcurrent([researcher, marketer, legal]);

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Analiza nuestra nueva estrategia de lanzamiento de producto.")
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

        Assert.Equal(3, byAuthor.Count);
        foreach (var (author, text) in byAuthor)
        {
            _output.WriteLine($"[{author}]: {text}\n");
        }

        _output.WriteLine("✅ Streaming concurrente de los 3 expertos completado.");
    }
}
