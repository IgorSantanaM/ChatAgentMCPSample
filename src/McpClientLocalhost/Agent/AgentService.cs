using System.Collections.Frozen;
using System.Text.Json;
using McpClientLocalhost.Configuration;
using McpClientLocalhost.Dtos;
using McpClientLocalhost.Mcp;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using OpenAI;
using OpenAI.Chat;

namespace McpClientLocalhost.Agent;


public sealed class AgentService(
    IOptions<AgentOptions> agentOptions,
    IOptions<OpenAiOptions> openAiOptions,
    IConversationStore conversationStore,
    ILogger<AgentService> logger,
    IMcpConnection mcpConnection) : IAgentService
{
    private readonly AgentOptions _agentOptions = agentOptions.Value;
    private readonly OpenAiOptions _openAiOptions = openAiOptions.Value;
    private readonly IConversationStore _conversationStore = conversationStore;
    private readonly ILogger<AgentService> _logger = logger;
    private AIAgent? _agent;
    private FrozenDictionary<string, McpClientTool> _mcpToolRegistry = FrozenDictionary<string, McpClientTool>.Empty;
    private readonly IMcpConnection _mcpConnection = mcpConnection;

    private async Task<AIAgent> GetOrCreateAgentAsync(CancellationToken cancellationToken)
    {
        if (_agent is not null)
            return _agent;

        var openAiClient = new OpenAIClient(_openAiOptions.ApiKey);
        var chatClient = openAiClient.GetChatClient(_openAiOptions.Model);
        await _mcpConnection.EnsureConnectedAsync(cancellationToken);

        var mcpTools = await _mcpConnection.Client.ListToolsAsync(options: null,
            cancellationToken: cancellationToken);

        _mcpToolRegistry = mcpTools.ToFrozenDictionary(t => t.Name);

        var agentTools = new List<AITool>();

        foreach(var mcpTool in mcpTools)
        {
            try
            {
                var tool = CreatAgentTool(mcpTool);
                agentTools.Add(tool);
            }
            catch(Exception ex)
            {
                _logger.LogWarning(ex, "Failed to add tool");
            }
        }

        _agent = chatClient.CreateAIAgent(
            instructions: _agentOptions.SystemPrompt,
            tools: []);

        return _agent;
    }

    public async Task<Dtos.ChatResponse> ProcessAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var conversationId = request.ConversationId ?? Guid.NewGuid().ToString("N");

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(_agentOptions.TimeoutSeconds));
        var timeoutToken = cts.Token;

        try
        {
            var agent = await GetOrCreateAgentAsync(timeoutToken);

            var thread = _conversationStore.GetThread(conversationId);
            if (thread == null)
            {
                thread = agent.GetNewThread();
                _conversationStore.SaveThread(conversationId, thread);
            }

            var runOptions = new AgentRunOptions();
            var result = await agent.RunAsync(request.Message, thread, options: runOptions, cancellationToken: timeoutToken);

            var responseText = result.Text ?? "I apologize, but I wasn't able to generate a response.";

            _logger.LogInformation(
                "Agent completed. Response: {Response}",
                responseText);

            return new Dtos.ChatResponse
            {
                Answer = responseText,
                ConversationId = conversationId,
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request");
            throw;
        }
    }

    private static string ExtractMcpResultContent(CallToolResult result)
    {
        if(result.Content is null || result.Content.Count == 0)
            return string.Empty;    

        return string.Join("\n", result.Content.Select(c => c.ToString()).Where(s => !string.IsNullOrEmpty(s)));
    }

    private async Task<string> InvokeMcpToolAsync(string toolName, string jsonArgs, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Invoking MCP tool '{ToolName}' with args: {Args}", toolName, jsonArgs);

            if(!_mcpToolRegistry.TryGetValue(toolName, out var tool))
            {
                var error = $"MCP tool '{toolName}' is not registered.";
                throw new InvalidOperationException(error);
                return error;
            }
            var argsDict = string.IsNullOrWhiteSpace(jsonArgs) ? [] : JsonDocument.Parse(jsonArgs).RootElement.EnumerateObject()
                .ToDictionary(prop => prop.Name, prop => (object?)prop.Value.ToString());

            var mcpResult = await _mcpConnection.Client.CallToolAsync(toolName, argsDict, options: null, cancellationToken: cancellationToken);
            var result = ExtractMcpResultContent(mcpResult);

            _logger.LogInformation("Tool {ToolName} invoked. Result: {Result}", toolName, result);

            return result;
        }
        catch(Exception ex)
        {
            _logger.LogError(ex, "Error invoking MCP Tool {Toolname}", toolName);
            return $"Error {ex.Message}";
        }
    }

    private AITool CreatAgentTool(McpClientTool mcpTool)
    {
        var toolName = mcpTool.Name;
        var toolDescription = mcpTool.Description;

        if(mcpTool.JsonSchema.ValueKind != JsonValueKind.Undefined && mcpTool.JsonSchema.ValueKind != JsonValueKind.Null)
        {
            var schemaJson = JsonSerializer.Serialize(mcpTool.JsonSchema, new JsonSerializerOptions { WriteIndented = false });
            toolDescription += $"\nParameters (JSON Schema): {schemaJson}";
        }

        var tool = AIFunctionFactory.Create(
            async (JsonElement arguments, CancellationToken ct) =>
            {
                return await InvokeMcpToolAsync(toolName, arguments.GetRawText());
            });

        _logger.LogInformation("Created Agent Framework tool for Mcp tool: {ToolName}", toolName);
        return tool;
    }
}