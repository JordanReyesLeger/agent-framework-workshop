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
/// Módulo 11: Orchestration — Handoff (con Agentes Gobernados en Microsoft Foundry Agent Service).
/// Demuestra la delegación dinámica de control entre un agente de triaje y agentes especialistas
/// que primero se crean/aseguran en Microsoft Foundry Agent Service dentro del mismo laboratorio
/// y después se mandan a llamar (GetExistingFoundryAgent) sin volverlos a crear.
/// </summary>
public class _11_OrchestrationHandoff
{
    private readonly ITestOutputHelper _output;

    private const string TriageAgentName = "triage-agent";
    private const string RefundAgentName = "refund-agent";
    private const string OrderAgentName = "order-agent";
    private const string ReturnAgentName = "return-agent";

    public _11_OrchestrationHandoff(ITestOutputHelper output)
    {
        _output = output;
    }

    // ---------- Tools simuladas para los agentes especialistas ----------

    [Description("Función simulada para procesar un reembolso para un número de pedido dado.")]
    private static string ProcessRefund(
        [Description("Número de pedido para procesar el reembolso")] string orderNumber)
        => $"Reembolso procesado exitosamente para el pedido {orderNumber}.";

    [Description("Función simulada para verificar el estado de un número de pedido dado.")]
    private static string CheckOrderStatus(
        [Description("Número de pedido para verificar el estado")] string orderNumber)
        => $"El pedido {orderNumber} está siendo procesado y se enviará en 2 días hábiles.";

    [Description("Función simulada para procesar una devolución para un número de pedido dado.")]
    private static string ProcessReturn(
        [Description("Número de pedido para procesar la devolución")] string orderNumber)
        => $"Devolución iniciada para el pedido {orderNumber}. Instrucciones enviadas por correo.";

    private static IList<AITool> GetTriageTools() =>
    [
        TestConfiguration.CreateHandoffToolDeclaration(1, "Transferir al agente de reembolsos (refund-agent)"),
        TestConfiguration.CreateHandoffToolDeclaration(2, "Transferir al agente de estado de pedidos (order-agent)"),
        TestConfiguration.CreateHandoffToolDeclaration(3, "Transferir al agente de devoluciones (return-agent)")
    ];

    private static IList<AITool> GetRefundTools() =>
    [
        AIFunctionFactory.Create(ProcessRefund),
        TestConfiguration.CreateHandoffToolDeclaration(1, "Transferir de vuelta a soporte de primera línea (triage-agent)")
    ];

    private static IList<AITool> GetOrderTools() =>
    [
        AIFunctionFactory.Create(CheckOrderStatus),
        TestConfiguration.CreateHandoffToolDeclaration(1, "Transferir de vuelta a soporte de primera línea (triage-agent)")
    ];

    private static IList<AITool> GetReturnTools() =>
    [
        AIFunctionFactory.Create(ProcessReturn),
        TestConfiguration.CreateHandoffToolDeclaration(1, "Transferir a refund-agent o regresar a triage-agent"),
        TestConfiguration.CreateHandoffToolDeclaration(2, "Transferir de vuelta a soporte de primera línea (triage-agent)")
    ];

    /// <summary>
    /// Paso 1 del laboratorio: Crea/asegura una sola vez los 4 agentes especialistas en Microsoft Foundry Agent Service.
    /// </summary>
    private static (ProjectsAgentVersion Triage, ProjectsAgentVersion Refund, ProjectsAgentVersion Order, ProjectsAgentVersion Return)
        EnsureLabSupportAgentsInFoundry()
    {
        var triageVer = TestConfiguration.EnsureFoundryAgent(
            agentName: TriageAgentName,
            description: "Agente de triaje que maneja consultas generales y enruta al especialista.",
            instructions:
                "Eres el soporte de primera línea en español.\n" +
                "- Si el cliente pide un reembolso, llama a handoff_to_1 (refund-agent).\n" +
                "- Si el cliente consulta el estado o envío de un pedido, llama a handoff_to_2 (order-agent).\n" +
                "- Si el cliente pide una devolución de producto, llama a handoff_to_3 (return-agent).\n" +
                "- Si el cliente solo agradece o se despide, responde amablemente en español sin hacer handoff.",
            tools: GetTriageTools());

        var refundVer = TestConfiguration.EnsureFoundryAgent(
            agentName: RefundAgentName,
            description: "Agente que maneja solicitudes de reembolso.",
            instructions:
                "Procesas solicitudes de reembolso usando ProcessRefund y respondes en español confirmando el reembolso. " +
                "Si el usuario cambia a otro tema que no sea reembolso, llama a handoff_to_1.",
            tools: GetRefundTools());

        var orderVer = TestConfiguration.EnsureFoundryAgent(
            agentName: OrderAgentName,
            description: "Agente que maneja seguimiento de pedidos y envíos.",
            instructions:
                "Manejas consultas de estado de pedidos y envíos usando CheckOrderStatus y respondes en español. " +
                "Si el usuario cambia a otro tema que no sea estado de pedido, llama a handoff_to_1.",
            tools: GetOrderTools());

        var returnVer = TestConfiguration.EnsureFoundryAgent(
            agentName: ReturnAgentName,
            description: "Agente que maneja procesamiento de devoluciones.",
            instructions:
                "Gestionas solicitudes de devolución de productos usando ProcessReturn y respondes en español. " +
                "Si el usuario solicita un reembolso adicional, llama a handoff_to_1.",
            tools: GetReturnTools());

        return (triageVer, refundVer, orderVer, returnVer);
    }

    /// <summary>
    /// Paso 2 del laboratorio: Manda a llamar a los 4 agentes YA registrados en Microsoft Foundry Agent Service
    /// sin volverlos a crear, verificando que la versión en Foundry permanece intacta.
    /// </summary>
    private static (FoundryAgent Triage, FoundryAgent Refund, FoundryAgent Order, FoundryAgent Return) GetExistingSupportAgents()
    {
        var (tVer, refVer, ordVer, retVer) = EnsureLabSupportAgentsInFoundry();

        Assert.Equal(tVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(TriageAgentName).GetLatestVersion().Version);
        Assert.Equal(refVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(RefundAgentName).GetLatestVersion().Version);
        Assert.Equal(ordVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(OrderAgentName).GetLatestVersion().Version);
        Assert.Equal(retVer.Version, TestConfiguration.GetExistingFoundryAgentRecord(ReturnAgentName).GetLatestVersion().Version);

        FoundryAgent triageAgent = TestConfiguration.GetExistingFoundryAgent(TriageAgentName, localTools: GetTriageTools());
        FoundryAgent refundAgent = TestConfiguration.GetExistingFoundryAgent(RefundAgentName, localTools: GetRefundTools());
        FoundryAgent orderAgent = TestConfiguration.GetExistingFoundryAgent(OrderAgentName, localTools: GetOrderTools());
        FoundryAgent returnAgent = TestConfiguration.GetExistingFoundryAgent(ReturnAgentName, localTools: GetReturnTools());

        return (triageAgent, refundAgent, orderAgent, returnAgent);
    }

    /// <summary>
    /// 1️⃣ y 2️⃣ Construye un workflow de handoff con rutas restringidas usando agentes de Foundry Agent Service
    /// (triage-agent → [order-agent, return-agent], return-agent → [refund-agent], especialistas → triage-agent).
    /// </summary>
    [Fact]
    public void Should_Build_Handoff_Workflow_With_Restricted_Routes()
    {
        var (triageAgent, refundAgent, orderAgent, returnAgent) = GetExistingSupportAgents();

        Workflow workflow = AgentWorkflowBuilder
            .CreateHandoffBuilderWith(triageAgent)
            // Triage NO puede mandar directo a refund — primero debe pasar por return
            .WithHandoffs(triageAgent, [orderAgent, returnAgent])
            // Solo el agente de return puede delegar a refund (devoluciones → reembolso)
            .WithHandoffs(returnAgent, [refundAgent])
            // Todos los especialistas pueden volver a triage
            .WithHandoffs([orderAgent, returnAgent, refundAgent], triageAgent, "Regresar a soporte de primera línea")
            .EmitAgentResponseUpdateEvents(true)
            .Build();

        Assert.NotNull(workflow);
        _output.WriteLine("✅ Workflow de handoff con agentes de Foundry Agent Service (recuperados sin recrear):");
        _output.WriteLine($"   {triageAgent.Name} ({triageAgent.Id}) → [{orderAgent.Name}, {returnAgent.Name}]");
        _output.WriteLine($"   {returnAgent.Name} ({returnAgent.Id}) → [{refundAgent.Name}]");
        _output.WriteLine($"   [{orderAgent.Name}, {returnAgent.Name}, {refundAgent.Name}] → {triageAgent.Name}");
    }

    /// <summary>
    /// 3️⃣ Modo autónomo — el agente de triaje en Foundry Agent Service recibe la solicitud de reembolso,
    /// hace handoff al especialista refund-agent en Foundry y éste ejecuta la herramienta ProcessRefund.
    /// </summary>
    [Fact]
    public async Task Should_Run_Autonomous_Handoff_For_Order_Refund()
    {
        var (triageAgent, refundAgent, orderAgent, returnAgent) = GetExistingSupportAgents();

        Workflow workflow = AgentWorkflowBuilder
            .CreateHandoffBuilderWith(triageAgent)
            .WithHandoffs(triageAgent, [refundAgent, orderAgent, returnAgent])
            .EmitAgentResponseUpdateEvents(true)
            .Build();

        var input = new List<ChatMessage>
        {
            new(ChatRole.User, "Procesa un reembolso para el pedido 12345")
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

        Assert.NotEmpty(byAuthor);
        foreach (var (author, text) in byAuthor)
        {
            _output.WriteLine($"🤖 [{author}]: {text}");
        }

        _output.WriteLine("\n✅ Demo de handoff autónomo completado.");
    }

    /// <summary>
    /// 4️⃣ Simulación multi-turno con handoffs entre distintos agentes especialistas de Foundry Agent Service:
    /// Turno 1: Reembolso del pedido 12345 → refund-agent
    /// Turno 2: Estado del pedido 67890 → order-agent
    /// Turno 3: Despedida → triage-agent
    /// </summary>
    [Fact]
    public async Task Should_Handle_Multi_Turn_Customer_Support_With_Handoffs()
    {
        var (triageAgent, refundAgent, orderAgent, returnAgent) = GetExistingSupportAgents();

        Workflow workflow = AgentWorkflowBuilder
            .CreateHandoffBuilderWith(triageAgent)
            .WithHandoffs(triageAgent, [refundAgent, orderAgent, returnAgent])
            .WithHandoffs([refundAgent, orderAgent, returnAgent], triageAgent, "Transferir de vuelta a triaje si el usuario cambia de tema")
            .EmitAgentResponseUpdateEvents(true)
            .Build();

        string[] userMessages =
        [
            "Necesito un reembolso para el pedido 12345",
            "Ahora revisa el estado de mi pedido 67890",
            "¡Eso es todo, gracias!"
        ];

        var conversationHistory = new List<ChatMessage>();

        foreach (string userMsg in userMessages)
        {
            _output.WriteLine($"\n👤 Usuario: {userMsg}");
            conversationHistory.Add(new ChatMessage(ChatRole.User, userMsg));

            await using StreamingRun run = await InProcessExecution.RunStreamingAsync(
                workflow, new List<ChatMessage>(conversationHistory));
            await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

            var turnText = new StringBuilder();
            string? activeAgent = null;

            await foreach (WorkflowEvent evt in run.WatchStreamAsync())
            {
                if (evt is AgentResponseUpdateEvent updateEvt)
                {
                    if (!string.IsNullOrEmpty(updateEvt.Update?.Text))
                    {
                        activeAgent = updateEvt.Update.AuthorName ?? updateEvt.ExecutorId;
                        turnText.Append(updateEvt.Update.Text);
                    }
                }
                else if (evt is AgentResponseEvent)
                {
                    continue;
                }
                else if (evt is WorkflowOutputEvent outputEvt)
                {
                    var outMsgs = outputEvt.As<List<ChatMessage>>();
                    if (outMsgs is { Count: > 0 })
                    {
                        var lastAssistant = outMsgs.LastOrDefault(m => m.Role == ChatRole.Assistant && !string.IsNullOrWhiteSpace(m.Text));
                        if (lastAssistant is not null)
                        {
                            conversationHistory.Add(lastAssistant);
                        }
                    }
                }
            }

            Assert.True(turnText.Length > 0, $"Se esperaba respuesta en el turno: {userMsg}");
            _output.WriteLine($"   🤖 [{activeAgent ?? "agente"}]: {turnText}");
        }

        _output.WriteLine("\n✅ Conversación multi-agente con handoffs completada.");
    }
}
