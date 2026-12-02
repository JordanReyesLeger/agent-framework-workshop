using System.ClientModel;
using System.Collections.Concurrent;
using System.Text.Json;
using Azure.AI.Extensions.OpenAI;
using Azure.AI.OpenAI;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Foundry;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;
using OpenAI.Responses;

#pragma warning disable OPENAI001 // Responses reasoning APIs are experimental in this SDK.

namespace AgentFrameworkTests.Helpers;

/// <summary>
/// Envuelve un <see cref="IChatClient"/> basado en la Responses API de OpenAI para
/// solicitar el resumen de razonamiento ("chain-of-thought summary") de los modelos
/// de razonamiento (serie GPT-5, o-series). El resumen llega como
/// <see cref="TextReasoningContent"/> en el streaming y en la respuesta.
/// </summary>
public sealed class ReasoningChatClient : DelegatingChatClient
{
    private readonly ResponseReasoningEffortLevel _effort;
    private readonly ResponseReasoningSummaryVerbosity _summary;
    private readonly bool? _storedOutputEnabled;

    public ReasoningChatClient(
        IChatClient innerClient,
        ResponseReasoningEffortLevel effort,
        ResponseReasoningSummaryVerbosity summary,
        bool? storedOutputEnabled = null)
        : base(innerClient)
    {
        _effort = effort;
        _summary = summary;
        _storedOutputEnabled = storedOutputEnabled;
    }

    private ChatOptions ApplyReasoning(ChatOptions? options)
    {
        options = options?.Clone() ?? new ChatOptions();

        // En modelos GPT-5.x con Responses API, 'temperature' solo se admite cuando
        // reasoning.effort es 'none'. Si el llamador pidió Temperature explícita,
        // usamos Effort = None para respetar la opción sin error HTTP 400.
        bool hasExplicitTemperature = options.Temperature.HasValue;
        var effort = hasExplicitTemperature ? ResponseReasoningEffortLevel.None : _effort;

        var previousFactory = options.RawRepresentationFactory;
        options.RawRepresentationFactory = client =>
        {
            var raw = previousFactory?.Invoke(client);
            if (raw is not CreateResponseOptions createOptions)
            {
                createOptions = new CreateResponseOptions();
            }

            if (_storedOutputEnabled.HasValue)
            {
                createOptions.StoredOutputEnabled = _storedOutputEnabled.Value;
            }

            createOptions.ReasoningOptions ??= new ResponseReasoningOptions();
            createOptions.ReasoningOptions.ReasoningEffortLevel ??= effort;
            if (!hasExplicitTemperature)
            {
                createOptions.ReasoningOptions.ReasoningSummaryVerbosity ??= _summary;
            }

            return createOptions;
        };

        return options;
    }

    public override Task<ChatResponse> GetResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
        => base.GetResponseAsync(messages, ApplyReasoning(options), cancellationToken);

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
        => base.GetStreamingResponseAsync(messages, ApplyReasoning(options), cancellationToken);
}

/// <summary>
/// Envuelve el <see cref="IChatClient"/> interno de un <see cref="FoundryAgent"/> para:
/// 1. Mantener automáticamente la sesión por defecto en el servidor de Foundry (<c>ConversationId</c> / <c>previous_response_id</c>)
///    cuando se invoca <c>agent.RunAsync("...")</c> sin pasar un <see cref="AgentSession"/> manual.
/// 2. Limpiar metadatos internos (<c>RawRepresentation</c> e ítems <c>rs_...</c> de razonamiento)
///    de mensajes previos de otros agentes cuando varios <see cref="FoundryAgent"/> participan
///    en una misma orquestación multi-agente (Sequential, Concurrent, Handoff o GroupChat).
/// </summary>
internal sealed class FoundryOrchestrationSanitizingChatClient(IChatClient innerClient)
    : DelegatingChatClient(innerClient)
{
    private string? _defaultConversationId;

    private static List<Microsoft.Extensions.AI.ChatMessage> SanitizeMessages(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages)
    {
        var list = new List<Microsoft.Extensions.AI.ChatMessage>();
        foreach (var msg in messages)
        {
            if (msg.Role == ChatRole.Assistant && !msg.Contents.OfType<FunctionCallContent>().Any())
            {
                list.Add(new Microsoft.Extensions.AI.ChatMessage(ChatRole.Assistant, msg.Text ?? string.Empty)
                {
                    AuthorName = msg.AuthorName
                });
            }
            else
            {
                list.Add(msg);
            }
        }
        return list;
    }

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var sanitized = SanitizeMessages(messages);

        // Si es una llamada directa de un solo turno de usuario sin sesión explícita,
        // encadenamos automáticamente el ConversationId (previous_response_id) en el servidor de Foundry.
        bool isDirectSingleUserCall = sanitized.Count == 1 && sanitized[0].Role == ChatRole.User;
        if (isDirectSingleUserCall && string.IsNullOrEmpty(options?.ConversationId) && !string.IsNullOrEmpty(_defaultConversationId))
        {
            options = options?.Clone() ?? new ChatOptions();
            options.ConversationId = _defaultConversationId;
        }

        ChatResponse response = await base.GetResponseAsync(sanitized, options, cancellationToken);

        if (isDirectSingleUserCall && !string.IsNullOrEmpty(response.ConversationId))
        {
            _defaultConversationId = response.ConversationId;
        }

        return response;
    }

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<Microsoft.Extensions.AI.ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
        => base.GetStreamingResponseAsync(SanitizeMessages(messages), options, cancellationToken);
}

/// <summary>
/// Clase auxiliar para configuración compartida en las pruebas del workshop.
/// Proporciona métodos estáticos para crear clientes de Azure OpenAI (Responses API + razonamiento)
/// y de Microsoft Foundry (<see cref="AIProjectClient"/>).
/// </summary>
public static class TestConfiguration
{
    private static readonly Lazy<IConfiguration> _configuration = new(() =>
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build());

    private static readonly Lazy<AzureOpenAIClient> _azureClient = new(() =>
    {
        var endpoint = Endpoint;
        var apiKey = ApiKey;

        if (!string.IsNullOrEmpty(apiKey))
        {
            return new AzureOpenAIClient(new Uri(endpoint), new ApiKeyCredential(apiKey));
        }

        return new AzureOpenAIClient(new Uri(endpoint), new DefaultAzureCredential());
    });

    /// <summary>
    /// Obtiene la configuración cargada desde appsettings.json / variables de entorno.
    /// </summary>
    public static IConfiguration Configuration => _configuration.Value;

    /// <summary>
    /// Endpoint del recurso Azure OpenAI / Microsoft Foundry.
    /// </summary>
    public static string Endpoint =>
        Configuration["AzureOpenAI:Endpoint"]
        ?? Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")
        ?? throw new InvalidOperationException("Falta la configuración AzureOpenAI:Endpoint");

    /// <summary>
    /// Endpoint del proyecto de Microsoft Foundry (formato https://&lt;recurso&gt;.services.ai.azure.com/api/projects/&lt;proyecto&gt;).
    /// </summary>
    public static string EndpointProject =>
        Configuration["AzureOpenAI:EndpointProject"]
        ?? Environment.GetEnvironmentVariable("FOUNDRY_PROJECT_ENDPOINT")
        ?? throw new InvalidOperationException("Falta la configuración AzureOpenAI:EndpointProject");

    /// <summary>
    /// API key opcional. Si está vacía se usa DefaultAzureCredential.
    /// </summary>
    public static string? ApiKey =>
        Configuration["AzureOpenAI:ApiKey"]
        ?? Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");

    /// <summary>
    /// Obtiene el nombre del despliegue (deployment) configurado.
    /// </summary>
    public static string DeploymentName =>
        Configuration["AzureOpenAI:DeploymentName"]
        ?? Configuration["AzureOpenAI:ChatDeployment"]
        ?? Environment.GetEnvironmentVariable("AZURE_OPENAI_MODEL")
        ?? Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT")
        ?? throw new InvalidOperationException("Falta la configuración AzureOpenAI:DeploymentName");

    /// <summary>
    /// Nombre del agente gestionado en Microsoft Foundry (Módulo 18).
    /// </summary>
    public static string FoundryAgentName =>
        Configuration["AzureOpenAI:FoundryAgentName"]
        ?? Environment.GetEnvironmentVariable("FOUNDRY_AGENT_NAME")
        ?? "mi-agente-taller";

    /// <summary>
    /// Indica si se usa Responses API con razonamiento por defecto (true).
    /// </summary>
    public static bool UseResponsesApi =>
        !bool.TryParse(Configuration["AzureOpenAI:UseResponsesApi"], out var value) || value;

    /// <summary>
    /// Nivel de esfuerzo de razonamiento configurado (low, medium, high, none).
    /// </summary>
    public static ResponseReasoningEffortLevel ReasoningEffort =>
        (Configuration["AzureOpenAI:ReasoningEffort"]?.Trim().ToLowerInvariant()) switch
        {
            "none" => ResponseReasoningEffortLevel.None,
            "medium" => ResponseReasoningEffortLevel.Medium,
            "high" => ResponseReasoningEffortLevel.High,
            _ => ResponseReasoningEffortLevel.Low
        };

    /// <summary>
    /// Verbosidad del resumen de razonamiento configurada (auto, concise, detailed).
    /// </summary>
    public static ResponseReasoningSummaryVerbosity ReasoningSummary =>
        (Configuration["AzureOpenAI:ReasoningSummary"]?.Trim().ToLowerInvariant()) switch
        {
            "concise" => ResponseReasoningSummaryVerbosity.Concise,
            "detailed" => ResponseReasoningSummaryVerbosity.Detailed,
            _ => ResponseReasoningSummaryVerbosity.Auto
        };

    /// <summary>
    /// Crea el cliente <see cref="IChatClient"/> por defecto (Responses API + razonamiento).
    /// </summary>
    public static IChatClient CreateChatClient(string? deployment = null, bool? storedOutputEnabled = null)
    {
        return UseResponsesApi
            ? CreateReasoningChatClient(deployment, storedOutputEnabled: storedOutputEnabled)
            : CreateChatCompletionsClient(deployment);
    }

    /// <summary>
    /// Crea un <see cref="IChatClient"/> basado en la Responses API con razonamiento habilitado.
    /// </summary>
    public static IChatClient CreateReasoningChatClient(
        string? deployment = null,
        ResponseReasoningEffortLevel? effort = null,
        ResponseReasoningSummaryVerbosity? summary = null,
        bool? storedOutputEnabled = null)
    {
        deployment ??= DeploymentName;
        var innerClient = _azureClient.Value.GetResponsesClient().AsIChatClient(deployment);
        return new ReasoningChatClient(
            innerClient,
            effort ?? ReasoningEffort,
            summary ?? ReasoningSummary,
            storedOutputEnabled);
    }

    /// <summary>
    /// Crea un <see cref="IChatClient"/> clásico basado en Chat Completions API.
    /// </summary>
    public static IChatClient CreateChatCompletionsClient(string? deployment = null)
    {
        return CreateOpenAIChatClient(deployment).AsIChatClient();
    }

    /// <summary>
    /// Crea el <see cref="ChatClient"/> nativo del SDK de OpenAI para un deployment dado.
    /// </summary>
    public static ChatClient CreateOpenAIChatClient(string? deployment = null)
    {
        deployment ??= DeploymentName;
        return _azureClient.Value.GetChatClient(deployment);
    }

    private static readonly Lazy<AIProjectClient> _foundryProjectClient = new(() =>
        new AIProjectClient(new Uri(EndpointProject), new DefaultAzureCredential()));

    private static readonly ConcurrentDictionary<string, (string Signature, ProjectsAgentVersion Version)> _ensuredLabAgents =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonElement _handoffParametersSchema = JsonDocument.Parse(
        """{"type":"object","properties":{"reasonForHandoff":{"description":"The reason for the handoff","type":["string","null"]}},"required":["reasonForHandoff"]}""")
        .RootElement.Clone();

    /// <summary>
    /// Crea un <see cref="AIProjectClient"/> apuntando al proyecto de Microsoft Foundry configurado.
    /// Requiere autenticación por token (DefaultAzureCredential / az login).
    /// </summary>
    public static AIProjectClient CreateFoundryProjectClient() => _foundryProjectClient.Value;

    /// <summary>
    /// Crea una declaración de herramienta de handoff compatible con <c>HandoffWorkflowBuilder</c>
    /// (<c>handoff_to_1</c>, <c>handoff_to_2</c>, etc.) para registrarla en Foundry Agent Service.
    /// </summary>
    public static AIFunctionDeclaration CreateHandoffToolDeclaration(int index, string description)
        => AIFunctionFactory.CreateDeclaration($"handoff_to_{index}", description, _handoffParametersSchema);

    /// <summary>
    /// Paso 1 (Gobernanza en Microsoft Foundry Agent Service):
    /// Asegura que el agente exista en el catálogo de Microsoft Foundry Agent Service con el modelo
    /// de razonamiento configurado (<see cref="DeploymentName"/> + <see cref="ReasoningEffort"/>).
    /// Si el agente ya existe en Foundry con la misma definición e instrucciones, NO crea una nueva versión,
    /// sino que reutiliza la versión existente en el servicio.
    /// </summary>
    public static ProjectsAgentVersion EnsureFoundryAgent(
        string agentName,
        string instructions,
        string? description = null,
        IList<AITool>? tools = null)
    {
        var responseTools = new List<ResponseTool>();
        var toolNames = new List<string>();

        if (tools is not null)
        {
            foreach (var tool in tools)
            {
                if (tool.GetService<ResponseTool>() is ResponseTool rt)
                {
                    responseTools.Add(rt);
                    toolNames.Add(rt.GetType().Name);
                }
                else if (tool is AIFunctionDeclaration fn)
                {
                    responseTools.Add(fn.AsOpenAIResponseTool());
                    toolNames.Add(fn.Name);
                }
            }
        }

        string signature = $"{DeploymentName}|{ReasoningEffort}|{ReasoningSummary}|{description}|{instructions}|{string.Join(",", toolNames)}";

        if (_ensuredLabAgents.TryGetValue(agentName, out var cached) && cached.Signature == signature)
        {
            return cached.Version;
        }

        var admin = CreateFoundryProjectClient().AgentAdministrationClient;

        // Verificar si el agente ya existe en Foundry Agent Service con la misma configuración
        try
        {
            ProjectsAgentRecord existingRecord = admin.GetAgent(agentName);
            ProjectsAgentVersion latest = existingRecord.GetLatestVersion();
            if (latest.Definition is DeclarativeAgentDefinition existingDef &&
                string.Equals(existingDef.Model, DeploymentName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existingDef.Instructions?.Trim(), instructions.Trim(), StringComparison.Ordinal) &&
                existingDef.Tools.Count == responseTools.Count)
            {
                var existingToolNames = existingDef.Tools
                    .OfType<FunctionTool>()
                    .Select(t => t.FunctionName)
                    .OrderBy(n => n, StringComparer.Ordinal)
                    .ToList();
                var requestedFuncNames = tools?
                    .OfType<AIFunctionDeclaration>()
                    .Select(t => t.Name)
                    .OrderBy(n => n, StringComparer.Ordinal)
                    .ToList() ?? [];

                if (existingToolNames.SequenceEqual(requestedFuncNames, StringComparer.Ordinal))
                {
                    _ensuredLabAgents[agentName] = (signature, latest);
                    return latest;
                }
            }
        }
        catch (ClientResultException ex) when (ex.Status == 404)
        {
            // El agente aún no existe en el proyecto de Foundry; se creará a continuación.
        }

        var definition = new DeclarativeAgentDefinition(model: DeploymentName)
        {
            Instructions = instructions,
            ReasoningOptions = new ResponseReasoningOptions
            {
                ReasoningEffortLevel = ReasoningEffort,
                ReasoningSummaryVerbosity = ReasoningSummary
            }
        };

        foreach (var rt in responseTools)
        {
            definition.Tools.Add(rt);
        }

        var creationOptions = new ProjectsAgentVersionCreationOptions(definition);
        if (!string.IsNullOrWhiteSpace(description))
        {
            creationOptions.Description = description;
        }

        ProjectsAgentVersion createdVersion = admin.CreateAgentVersion(agentName: agentName, options: creationOptions);
        _ensuredLabAgents[agentName] = (signature, createdVersion);
        return createdVersion;
    }

    /// <summary>
    /// Paso 2 (Consumo gobernado sin recrear):
    /// Consulta un agente que YA existe en Microsoft Foundry Agent Service (<c>admin.GetAgent(agentName)</c>)
    /// y devuelve su registro <see cref="ProjectsAgentRecord"/> sin crear una nueva versión.
    /// </summary>
    public static ProjectsAgentRecord GetExistingFoundryAgentRecord(string agentName)
    {
        var admin = CreateFoundryProjectClient().AgentAdministrationClient;
        return admin.GetAgent(agentName);
    }

    /// <summary>
    /// Paso 2 (Consumo gobernado sin recrear):
    /// Manda a llamar un agente YA registrado en Microsoft Foundry Agent Service por su nombre,
    /// recuperándolo con <c>GetAgent(agentName)</c> y envolviéndolo como <see cref="FoundryAgent"/>
    /// SIN volverlo a crear.
    /// </summary>
    public static FoundryAgent GetExistingFoundryAgent(
        string agentName,
        IList<AITool>? localTools = null)
    {
        AIProjectClient projectClient = CreateFoundryProjectClient();
        ProjectsAgentRecord agentRecord = projectClient.AgentAdministrationClient.GetAgent(agentName);
        ProjectsAgentVersion latestVersion = agentRecord.GetLatestVersion();

        // Si localTools incluye declaraciones puras (ej. handoff_to_1 interceptadas por HandoffWorkflowBuilder),
        // vinculamos por AgentReference(name, version) del registro recuperado para no exigir delegado local en handoff_to_N.
        bool hasDeclarationOnlyTool = localTools?.Any(t => t is AIFunctionDeclaration and not AIFunction) == true;
        if (hasDeclarationOnlyTool)
        {
            return projectClient.AsAIAgent(
                new AgentReference(agentRecord.Name, latestVersion.Version),
                tools: localTools,
                clientFactory: inner => new FoundryOrchestrationSanitizingChatClient(inner));
        }

        return projectClient.AsAIAgent(
            agentRecord,
            tools: localTools,
            clientFactory: inner => new FoundryOrchestrationSanitizingChatClient(inner));
    }

    /// <summary>
    /// Crea un AIAgent usando .AsAIAgent() configurado con Responses API + razonamiento.
    /// </summary>
    public static AIAgent CreateAgent(
        string? instructions = null,
        string? name = null,
        string? description = null,
        IList<AITool>? tools = null)
    {
        return CreateChatClient().AsAIAgent(
            instructions: instructions,
            name: name,
            description: description,
            tools: tools);
    }

    /// <summary>
    /// Crea un AIAgent usando .AsAIAgent() con opciones personalizadas.
    /// </summary>
    public static AIAgent CreateAgent(ChatClientAgentOptions options, bool? storedOutputEnabled = null)
    {
        return CreateChatClient(storedOutputEnabled: storedOutputEnabled).AsAIAgent(options);
    }
}
