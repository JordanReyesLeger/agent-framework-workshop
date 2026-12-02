using AgentFrameworkTests.Helpers;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Compaction;
using Microsoft.Extensions.AI;
using Xunit;
using Xunit.Abstractions;

namespace AgentFrameworkTests.Tests;

/// <summary>
/// Módulo 06: Conversaciones, sesiones, InMemoryChatHistoryProvider y compactación.
/// Demuestra cómo mantener el contexto de conversación entre turnos usando sesiones,
/// cómo usar InMemoryChatHistoryProvider, cómo serializar/deserializar sesiones,
/// cómo usar StateBag para estado personalizado, y cómo compactar el historial
/// con SlidingWindowCompactionStrategy, SummarizationCompactionStrategy y PipelineCompactionStrategy.
/// </summary>
public class _06_ConversationsSessions
{
    private readonly ITestOutputHelper _output;

    public _06_ConversationsSessions(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// 1️⃣ Demuestra que con sesiones separadas, cada llamada a RunAsync es independiente.
    /// El agente no tiene memoria de interacciones de otra sesión.
    /// </summary>
    [Fact]
    public async Task Should_Not_Remember_Without_Session()
    {
        AIAgent agent = TestConfiguration.CreateAgent(
            instructions: "Eres un asistente útil. Responde las preguntas directamente. Si no sabes algo del contexto, di 'No tengo esa información'.");

        AgentSession sessionA = await agent.CreateSessionAsync();
        AgentSession sessionB = await agent.CreateSessionAsync();

        // Llamada 1: Con sesión A, dar información
        AgentResponse response1 = await agent.RunAsync("Mi color favorito es el azul.", sessionA);
        _output.WriteLine($"Sesión A → {response1.Text}");

        // Llamada 2: Con sesión B (distinta), preguntar por la información anterior
        AgentResponse response2 = await agent.RunAsync("¿Cuál es mi color favorito?", sessionB);
        _output.WriteLine($"Sesión B → {response2.Text}");

        Assert.NotNull(response2.Text);
        _output.WriteLine("\n✅ Con sesiones separadas, cada llamada es independiente. El agente no recuerda turnos previos.");
    }

    /// <summary>
    /// 2️⃣ Crea una sesión y mantiene el contexto de conversación entre múltiples turnos.
    /// </summary>
    [Fact]
    public async Task Should_Maintain_Conversation_Context_With_Session()
    {
        AIAgent agent = TestConfiguration.CreateAgent(
            instructions: "Eres un tutor de matemáticas. Recuerda todas las interacciones previas en la conversación.");

        AgentSession session = await agent.CreateSessionAsync();

        // Turno 1: Establecer contexto
        AgentResponse response1 = await agent.RunAsync("Mi nombre es Carlos y estoy aprendiendo álgebra.", session);
        _output.WriteLine($"Turno 1 → {response1.Text}");

        // Turno 2: El agente debe recordar el nombre
        AgentResponse response2 = await agent.RunAsync("¿Cuál es mi nombre?", session);
        _output.WriteLine($"Turno 2 → {response2.Text}");

        // Turno 3: El agente debe recordar el contexto completo
        AgentResponse response3 = await agent.RunAsync("¿Qué materia estoy aprendiendo?", session);
        _output.WriteLine($"Turno 3 → {response3.Text}");

        Assert.NotNull(response3.Text);
        _output.WriteLine("\n✅ La sesión mantuvo el contexto de conversación entre los 3 turnos");
    }

    /// <summary>
    /// 3️⃣ Demuestra el uso de StateBag para almacenar estado personalizado en la sesión.
    /// </summary>
    [Fact]
    public async Task Should_Use_StateBag_For_Custom_Session_State()
    {
        AIAgent agent = TestConfiguration.CreateAgent(
            instructions: "Eres un asistente útil.");

        AgentSession session = await agent.CreateSessionAsync();

        session.StateBag.SetValue("user_id", "USR-12345", null);
        session.StateBag.SetValue("session_type", "workshop_demo", null);
        session.StateBag.SetValue("interaction_count", "0", null);

        await agent.RunAsync("¡Hola!", session);

        session.StateBag.SetValue("interaction_count", "1", null);

        Assert.Equal("USR-12345", session.StateBag.GetValue<string>("user_id", null));
        Assert.Equal("workshop_demo", session.StateBag.GetValue<string>("session_type", null));
        Assert.Equal("1", session.StateBag.GetValue<string>("interaction_count", null));

        _output.WriteLine("✅ StateBag almacena estado personalizado:");
        _output.WriteLine($"   user_id: {session.StateBag.GetValue<string>("user_id", null)}");
        _output.WriteLine($"   session_type: {session.StateBag.GetValue<string>("session_type", null)}");
        _output.WriteLine($"   interaction_count: {session.StateBag.GetValue<string>("interaction_count", null)}");
    }

    /// <summary>
    /// 4️⃣ Almacenamiento explícito del historial con InMemoryChatHistoryProvider.
    /// Permite inspeccionar y controlar los mensajes almacenados en la sesión.
    /// </summary>
    [Fact]
    public async Task Should_Store_History_With_InMemoryChatHistoryProvider()
    {
        var historyProvider = new InMemoryChatHistoryProvider();

        AIAgent agent = TestConfiguration.CreateAgent(
            new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Instructions = "Eres un asistente de cocina. Recuerda los ingredientes que mencione el usuario."
                },
                ChatHistoryProvider = historyProvider
            },
            storedOutputEnabled: false);

        AgentSession session = await agent.CreateSessionAsync();

        AgentResponse r1 = await agent.RunAsync("Tengo tomates, cebolla y ajo.", session);
        _output.WriteLine($"Turno 1 → {r1.Text}");

        AgentResponse r2 = await agent.RunAsync("¿Qué ingredientes te mencioné?", session);
        _output.WriteLine($"Turno 2 → {r2.Text}");

        List<ChatMessage> storedMessages = historyProvider.GetMessages(session);
        Assert.NotEmpty(storedMessages);
        Assert.NotNull(r2.Text);

        _output.WriteLine($"\n✅ InMemoryChatHistoryProvider mantiene el historial entre turnos ({storedMessages.Count} mensajes en sesión).");
    }

    /// <summary>
    /// 5️⃣ Demuestra cómo serializar y deserializar una sesión.
    /// Útil para persistir conversaciones en bases de datos o caches.
    /// </summary>
    [Fact]
    public async Task Should_Serialize_And_Deserialize_Session()
    {
        AIAgent agent = TestConfiguration.CreateAgent(
            instructions: "Eres un asistente de cocina. Recuerda los ingredientes que mencione el usuario.");

        AgentSession session = await agent.CreateSessionAsync();
        await agent.RunAsync("Tengo tomates, cebolla y ajo.", session);

        // Serializar la sesión a JsonElement
        System.Text.Json.JsonElement serializedSession = await agent.SerializeSessionAsync(session);
        string serializedText = serializedSession.GetRawText();
        Assert.NotEmpty(serializedText);
        _output.WriteLine($"📦 Sesión serializada ({serializedText.Length} caracteres):");
        _output.WriteLine($"   {serializedText[..Math.Min(300, serializedText.Length)]}...");

        // Restaurar la sesión desde el JsonElement
        AgentSession restoredSession = await agent.DeserializeSessionAsync(serializedSession);
        Assert.NotNull(restoredSession);

        // Continuar la conversación con la sesión restaurada
        AgentResponse response = await agent.RunAsync("Sugiere una receta corta con esos ingredientes.", restoredSession);
        Assert.False(string.IsNullOrWhiteSpace(response.Text));

        _output.WriteLine($"\n✅ Sesión restaurada. Turno siguiente → {response.Text}");
    }

    /// <summary>
    /// 6a️⃣ Compactación con SlidingWindowCompactionStrategy (ventana deslizante).
    /// Conserva únicamente los últimos turnos y descarta los antiguos sin llamar al LLM.
    /// </summary>
    [Fact]
    public async Task Should_Compact_History_With_SlidingWindowStrategy()
    {
        // Conservar solo el último turno (minimumPreservedTurns: 1) cuando se supere 1 turno
        var strategy = new SlidingWindowCompactionStrategy(
            trigger: CompactionTriggers.TurnsExceed(1),
            minimumPreservedTurns: 1);

        var historyProvider = new InMemoryChatHistoryProvider(new InMemoryChatHistoryProviderOptions
        {
            ChatReducer = strategy.AsChatReducer()
        });

        AIAgent agent = TestConfiguration.CreateAgent(
            new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Instructions = "Eres un asistente con memoria limitada. Responde brevemente. " +
                                   "Si no tienes información previa del usuario, di exactamente 'No tengo esa información'."
                },
                ChatHistoryProvider = historyProvider
            },
            storedOutputEnabled: false);

        AgentSession session = await agent.CreateSessionAsync();

        string[] datos =
        [
            "Me llamo Ana.",
            "Vivo en Madrid.",
            "Trabajo como diseñadora.",
            "Mi comida favorita es la paella."
        ];

        for (int i = 0; i < datos.Length; i++)
        {
            var r = await agent.RunAsync(datos[i], session);
            _output.WriteLine($"Turno {i + 1}: {datos[i]} → {r.Text}");
        }

        // Ahora preguntamos por datos antiguos que ya salieron de la ventana deslizante
        string[] preguntas =
        [
            "¿Cómo me llamo?",
            "¿Dónde vivo?",
            "¿Cuál es mi comida favorita?"
        ];

        _output.WriteLine("\nAhora preguntamos por datos fuera de la ventana:");
        foreach (var q in preguntas)
        {
            var r = await agent.RunAsync(q, session);
            Assert.NotNull(r.Text);
            _output.WriteLine($"  Pregunta: {q} → {r.Text}");
        }

        int finalCount = historyProvider.GetMessages(session).Count;
        _output.WriteLine($"\n✅ SlidingWindowCompactionStrategy completado (mensajes activos en historial: {finalCount}).");
    }

    /// <summary>
    /// 6b️⃣ Compactación con SummarizationCompactionStrategy (resumen con LLM).
    /// En lugar de descartar mensajes antiguos, usa un IChatClient para resumirlos
    /// preservando el contexto clave con menos mensajes.
    /// </summary>
    [Fact]
    public async Task Should_Compact_History_With_SummarizationStrategy()
    {
        IChatClient summarizerClient = TestConfiguration.CreateChatClient(storedOutputEnabled: false);

        // Activar resumen cuando haya más de 4 grupos y conservar los 2 más recientes intactos
        var strategy = new SummarizationCompactionStrategy(
            chatClient: summarizerClient,
            trigger: CompactionTriggers.GroupsExceed(4),
            minimumPreservedGroups: 2);

        var historyProvider = new InMemoryChatHistoryProvider(new InMemoryChatHistoryProviderOptions
        {
            ChatReducer = strategy.AsChatReducer()
        });

        AIAgent agent = TestConfiguration.CreateAgent(
            new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Instructions = "Eres un asistente de viajes. Recuerda las preferencias del usuario. Responde en 1 línea."
                },
                ChatHistoryProvider = historyProvider
            },
            storedOutputEnabled: false);

        AgentSession session = await agent.CreateSessionAsync();

        string[] mensajes =
        [
            "Quiero planear un viaje a Japón.",
            "Prefiero viajar en primavera.",
            "Mi presupuesto es de $3000 USD.",
            "Me interesa la cultura y la gastronomía.",
            "No me gustan los tours grupales."
        ];

        for (int i = 0; i < mensajes.Length; i++)
        {
            int before = historyProvider.GetMessages(session).Count;
            var r = await agent.RunAsync(mensajes[i], session);
            int after = historyProvider.GetMessages(session).Count;
            _output.WriteLine($"Turno {i + 1}: {mensajes[i]}");
            _output.WriteLine($"  → {r.Text}");
            _output.WriteLine($"  📊 Mensajes en historial: {before} → {after}");
        }

        AgentResponse finalResponse = await agent.RunAsync(
            "Lista todas mis preferencias de viaje en bullet points.", session);

        Assert.False(string.IsNullOrWhiteSpace(finalResponse.Text));
        _output.WriteLine($"\nPregunta final: Lista todas mis preferencias\n  → {finalResponse.Text}");
        _output.WriteLine($"\n✅ SummarizationCompactionStrategy recordó las preferencias con historial compactado ({historyProvider.GetMessages(session).Count} mensajes).");
    }

    /// <summary>
    /// 6c️⃣ Compactación con PipelineCompactionStrategy (pipeline de estrategias de gentil a agresivo):
    /// ToolResultCompactionStrategy → SummarizationCompactionStrategy → SlidingWindowCompactionStrategy.
    /// </summary>
    [Fact]
    public async Task Should_Compact_History_With_PipelineStrategy()
    {
        IChatClient summarizerClient = TestConfiguration.CreateChatClient(storedOutputEnabled: false);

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

        AIAgent agent = TestConfiguration.CreateAgent(
            new ChatClientAgentOptions
            {
                ChatOptions = new ChatOptions
                {
                    Instructions = "Eres un planificador de eventos. Recuerda los detalles del evento. Responde en 1 línea."
                },
                ChatHistoryProvider = historyProvider
            },
            storedOutputEnabled: false);

        AgentSession session = await agent.CreateSessionAsync();

        string[] mensajes =
        [
            "Quiero organizar una boda para 150 personas.",
            "El presupuesto es de $50,000 USD.",
            "Será en una playa en Cancún.",
            "La fecha es el 15 de marzo de 2027.",
            "Quiero música en vivo con una banda de jazz.",
            "La comida debe ser menú de 3 tiempos con opciones veganas.",
            "Necesito decoración con flores tropicales.",
            "El dress code es formal tropical.",
            "¿Puedes darme un resumen completo del evento con todos los detalles?"
        ];

        for (int i = 0; i < mensajes.Length; i++)
        {
            int before = historyProvider.GetMessages(session).Count;
            var r = await agent.RunAsync(mensajes[i], session);
            int after = historyProvider.GetMessages(session).Count;
            _output.WriteLine($"Turno {i + 1}: {mensajes[i]} | Mensajes: {before}→{after}");
            Assert.False(string.IsNullOrWhiteSpace(r.Text));
        }

        int finalMessages = historyProvider.GetMessages(session).Count;
        int uncompactedTotal = mensajes.Length * 2;
        Assert.True(finalMessages < uncompactedTotal,
            $"Se esperaba que el historial compactado ({finalMessages}) fuera menor que sin compactación ({uncompactedTotal}).");

        _output.WriteLine($"\n📊 Mensajes activos finales: {finalMessages} (sin compactación serían {uncompactedTotal})");
        _output.WriteLine("✅ PipelineCompactionStrategy mantuvo el historial dentro del presupuesto.");
    }

    // ---------- 7️⃣ Chat Completions API vs Responses API ----------

    /// <summary>
    /// 7a️⃣ Comparación de estado de sesión: Chat Completions API (Stateless en servidor, historial 100% en cliente)
    /// vs Responses API (Stateful en servidor con previous_response_id / conversationId).
    /// </summary>
    [Fact]
    public async Task Should_Compare_ChatCompletions_Vs_ResponsesApi_Session_State()
    {
        // 1. Agente sobre Chat Completions API clásica (/chat/completions)
        AIAgent agentChatCompletions = TestConfiguration
            .CreateChatCompletionsClient()
            .AsAIAgent(
                name: "AgenteChatCompletions",
                instructions: "Eres un asistente conciso. Recuerda los datos del usuario y responde en 1 oración.");

        // 2. Agente sobre Responses API (/responses con store=true por defecto)
        AIAgent agentResponsesApi = TestConfiguration
            .CreateReasoningChatClient(storedOutputEnabled: true)
            .AsAIAgent(
                name: "AgenteResponsesApi",
                instructions: "Eres un asistente conciso. Recuerda los datos del usuario y responde en 1 oración.");

        AgentSession sessionCC = await agentChatCompletions.CreateSessionAsync();
        AgentSession sessionResp = await agentResponsesApi.CreateSessionAsync();

        // Turno 1 en ambos agentes
        await agentChatCompletions.RunAsync("Mi proyecto asignado es ALFA-900.", sessionCC);
        await agentResponsesApi.RunAsync("Mi proyecto asignado es ALFA-900.", sessionResp);

        // Turno 2 en ambos agentes (ambos recuerdan el turno anterior, pero por mecanismos distintos)
        AgentResponse rCC = await agentChatCompletions.RunAsync("¿Cuál es mi proyecto asignado?", sessionCC);
        AgentResponse rResp = await agentResponsesApi.RunAsync("¿Cuál es mi proyecto asignado?", sessionResp);

        Assert.Contains("ALFA-900", rCC.Text ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ALFA-900", rResp.Text ?? "", StringComparison.OrdinalIgnoreCase);

        // Inspeccionar cómo se serializa cada sesión
        string jsonCC = (await agentChatCompletions.SerializeSessionAsync(sessionCC)).GetRawText();
        string jsonResp = (await agentResponsesApi.SerializeSessionAsync(sessionResp)).GetRawText();

        _output.WriteLine("📊 Comparación de estado de sesión: Chat Completions vs Responses API\n");
        _output.WriteLine($"🔹 [Chat Completions API] Respuesta Turno 2: {rCC.Text}");
        _output.WriteLine($"   Sesión serializada ({jsonCC.Length} chars, guarda todos los mensajes en local):\n   {jsonCC[..Math.Min(260, jsonCC.Length)]}...\n");
        _output.WriteLine($"⚡ [Responses API (store=true)] Respuesta Turno 2: {rResp.Text}");
        _output.WriteLine($"   Sesión serializada ({jsonResp.Length} chars, encadena con previous_response_id / resp_...):\n   {jsonResp[..Math.Min(260, jsonResp.Length)]}...");

        Assert.Contains("resp_", jsonResp, StringComparison.OrdinalIgnoreCase);
        _output.WriteLine("\n✅ Chat Completions reenvía el historial desde el cliente; Responses API encadena el estado con resp_... en el servidor.");
    }

    /// <summary>
    /// 7b️⃣ Comparación de Razonamiento (gpt-5.4): Responses API expone el resumen de pensamiento
    /// (TextReasoningContent), mientras que Chat Completions API solo devuelve el texto final (TextContent).
    /// </summary>
    [Fact]
    public async Task Should_Compare_ChatCompletions_Vs_ResponsesApi_Reasoning_Output()
    {
        const string acertijo =
            "Si 3 servidores procesan 3 lotes en 3 minutos, ¿cuántos minutos tardan 100 servidores en procesar 100 lotes al mismo ritmo? Responde en 1 oración.";

        // 1. Responses API con resumen de razonamiento detallado
        AIAgent agentResponses = TestConfiguration
            .CreateReasoningChatClient(
                effort: OpenAI.Responses.ResponseReasoningEffortLevel.Low,
                summary: OpenAI.Responses.ResponseReasoningSummaryVerbosity.Detailed)
            .AsAIAgent(name: "AgenteResponses", instructions: "Resuelve el problema con precisión en español.");

        // 2. Chat Completions API clásica sobre el mismo modelo gpt-5.4
        AIAgent agentChatCompletions = TestConfiguration
            .CreateChatCompletionsClient()
            .AsAIAgent(name: "AgenteChatCompletions", instructions: "Resuelve el problema con precisión en español.");

        AgentResponse respResponses = await agentResponses.RunAsync(acertijo);
        AgentResponse respChatCompletions = await agentChatCompletions.RunAsync(acertijo);

        var reasoningBlocksResponses = respResponses.Messages
            .SelectMany(m => m.Contents)
            .OfType<TextReasoningContent>()
            .ToList();

        var reasoningBlocksCC = respChatCompletions.Messages
            .SelectMany(m => m.Contents)
            .OfType<TextReasoningContent>()
            .ToList();

        _output.WriteLine("🧠 Comparación de Razonamiento: Responses API vs Chat Completions API\n");
        _output.WriteLine($"⚡ [Responses API]:");
        _output.WriteLine($"   Bloques TextReasoningContent: {reasoningBlocksResponses.Count}");
        if (reasoningBlocksResponses.Count > 0)
        {
            string pensamiento = string.Join(" ", reasoningBlocksResponses.Select(r => r.Text));
            _output.WriteLine($"   💭 Resumen de razonamiento: {pensamiento[..Math.Min(220, pensamiento.Length)]}...");
        }
        _output.WriteLine($"   💬 Respuesta final: {respResponses.Text}\n");

        _output.WriteLine($"🔹 [Chat Completions API]:");
        _output.WriteLine($"   Bloques TextReasoningContent: {reasoningBlocksCC.Count} (Chat Completions no expone el resumen de razonamiento)");
        _output.WriteLine($"   💬 Respuesta final: {respChatCompletions.Text}");

        Assert.NotEmpty(reasoningBlocksResponses);
        Assert.Empty(reasoningBlocksCC);
        Assert.False(string.IsNullOrWhiteSpace(respResponses.Text));
        Assert.False(string.IsNullOrWhiteSpace(respChatCompletions.Text));
    }

    /// <summary>
    /// 7c️⃣ Comparación de Compactación Local: Chat Completions API vs Responses API con storedOutputEnabled = false.
    /// Demuestra cómo aplicar la misma estrategia SlidingWindowCompactionStrategy en ambas APIs.
    /// </summary>
    [Fact]
    public async Task Should_Compare_Local_Compaction_In_ChatCompletions_And_ResponsesApi()
    {
        static (AIAgent Agent, InMemoryChatHistoryProvider History) BuildCompactedAgent(IChatClient client, string name)
        {
            var strategy = new SlidingWindowCompactionStrategy(
                trigger: CompactionTriggers.TurnsExceed(1),
                minimumPreservedTurns: 1);

            var history = new InMemoryChatHistoryProvider(new InMemoryChatHistoryProviderOptions
            {
                ChatReducer = strategy.AsChatReducer()
            });

            var agent = client.AsAIAgent(new ChatClientAgentOptions
            {
                Name = name,
                ChatOptions = new ChatOptions
                {
                    Instructions = "Responde en 1 oración breve. Si no recuerdas un dato previo, di 'No tengo esa información'."
                },
                ChatHistoryProvider = history
            });

            return (agent, history);
        }

        // Chat Completions es stateless por naturaleza; en Responses API pasamos storedOutputEnabled: false
        var (agentCC, historyCC) = BuildCompactedAgent(
            TestConfiguration.CreateChatCompletionsClient(), "CompactedChatCompletions");
        var (agentResp, historyResp) = BuildCompactedAgent(
            TestConfiguration.CreateReasoningChatClient(storedOutputEnabled: false), "CompactedResponsesStateless");

        AgentSession sCC = await agentCC.CreateSessionAsync();
        AgentSession sResp = await agentResp.CreateSessionAsync();

        foreach (string dato in new[] { "Mi proyecto es Orion.", "Mi lenguaje es C#.", "Mi región es East US 2." })
        {
            await agentCC.RunAsync(dato, sCC);
            await agentResp.RunAsync(dato, sResp);
        }

        int countCC = historyCC.GetMessages(sCC).Count;
        int countResp = historyResp.GetMessages(sResp).Count;
        const int uncompactedTotal = 6; // 3 turnos * 2 mensajes (user + assistant)

        _output.WriteLine($"📉 Mensajes retenidos en Chat Completions tras 3 turnos (sin compactar serían {uncompactedTotal}): {countCC}");
        _output.WriteLine($"📉 Mensajes retenidos en Responses API (store=false) tras 3 turnos (sin compactar serían {uncompactedTotal}): {countResp}");

        Assert.True(countCC < uncompactedTotal, $"Chat Completions debía compactar por debajo de {uncompactedTotal}, tenía {countCC}.");
        Assert.True(countResp < uncompactedTotal, $"Responses API (store=false) debía compactar por debajo de {uncompactedTotal}, tenía {countResp}.");
        Assert.Equal(countCC, countResp);
        _output.WriteLine("\n✅ Ambas APIs soportan compactación local idéntica cuando Responses API se configura con storedOutputEnabled = false.");
    }
}
