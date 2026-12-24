using System.Text.Json;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Models;
using Google.GenAI;
using Google.GenAI.Types;

namespace GeminiWorker.Agent.Clients;

/// <summary>
/// Adapts the official Google.GenAI SDK to <see cref="IGeminiClientAdapter"/>.
/// </summary>
public sealed class GoogleGenAiClientAdapter : IGeminiClientAdapter
{
    #region Fields

    private readonly string? _explicitApiKey;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="GoogleGenAiClientAdapter"/>.
    /// </summary>
    /// <param name="explicitApiKey">Optional API key override.</param>
    public GoogleGenAiClientAdapter(string? explicitApiKey = null)
    {
        _explicitApiKey = explicitApiKey;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<AgentModelTurn> GenerateTurnAsync(
        string model,
        string systemInstruction,
        IReadOnlyList<AgentChatMessage> messages,
        IReadOnlyList<IWorkerTool> tools,
        string? apiKeyOverride = null,
        CancellationToken ct = default
    )
    {
        string apiKey = ResolveApiKey(apiKeyOverride);
        Client client = new(apiKey: apiKey);

        List<Content> contents = MapMessages(messages);
        GenerateContentConfig config = BuildConfig(systemInstruction, tools);

        GenerateContentResponse response =
            await client.Models.GenerateContentAsync(
                model: model,
                contents: contents,
                config: config,
                cancellationToken: ct
            );

        return MapResponse(response);
    }

    #endregion

    #region Private Helpers

    private string ResolveApiKey(string? apiKeyOverride)
    {
        if (!string.IsNullOrWhiteSpace(apiKeyOverride))
        {
            return apiKeyOverride;
        }

        if (!string.IsNullOrWhiteSpace(_explicitApiKey))
        {
            return _explicitApiKey;
        }

        string? geminiKey = System.Environment.GetEnvironmentVariable(
            "GEMINI_API_KEY"
        );
        if (!string.IsNullOrWhiteSpace(geminiKey)) return geminiKey;

        string? googleKey = System.Environment.GetEnvironmentVariable(
            "GOOGLE_API_KEY"
        );
        if (!string.IsNullOrWhiteSpace(googleKey)) return googleKey;

        throw new InvalidOperationException(
            "Missing GEMINI_API_KEY or GOOGLE_API_KEY environment variable."
        );
    }

    private static GenerateContentConfig BuildConfig(
        string systemInstruction,
        IReadOnlyList<IWorkerTool> tools
    )
    {
        GenerateContentConfig config = new();

        if (!string.IsNullOrWhiteSpace(systemInstruction))
        {
            Part instructionPart = new() { Text = systemInstruction };
            Content instructionContent = new()
            {
                Role = "user",
                Parts = [instructionPart]
            };
            config.SystemInstruction = instructionContent;
        }

        if (tools.Count > 0)
        {
            List<FunctionDeclaration> declarations = BuildDeclarations(tools);
            Tool toolDef = new() { FunctionDeclarations = declarations };
            config.Tools = [toolDef];
        }

        return config;
    }

    private static List<FunctionDeclaration> BuildDeclarations(
        IReadOnlyList<IWorkerTool> tools
    )
    {
        List<FunctionDeclaration> declarations = new();
        foreach (IWorkerTool tool in tools)
        {
            FunctionDeclaration declaration = new()
            {
                Name = tool.Name,
                Description = tool.Description,
                ParametersJsonSchema = tool.ParametersSchema
            };
            declarations.Add(declaration);
        }

        return declarations;
    }

    private static List<Content> MapMessages(
        IReadOnlyList<AgentChatMessage> messages
    )
    {
        List<Content> contents = new();
        foreach (AgentChatMessage message in messages)
        {
            Content content = message.Role switch
            {
                "model" => BuildModelContent(message),
                "tool" => BuildToolContent(message),
                _ => BuildUserContent(message)
            };
            contents.Add(content);
        }

        return contents;
    }

    private static Content BuildUserContent(AgentChatMessage message)
    {
        Part part = new() { Text = message.Text ?? string.Empty };
        Content content = new()
        {
            Role = "user",
            Parts = [part]
        };
        return content;
    }

    private static Content BuildModelContent(AgentChatMessage message)
    {
        List<Part> parts = new();
        if (!string.IsNullOrEmpty(message.Text))
        {
            parts.Add(new Part { Text = message.Text });
        }

        if (message.ToolCalls is not null)
        {
            foreach (AgentToolCall call in message.ToolCalls)
            {
                Dictionary<string, object>? argsMap =
                    DeserializeArgsDictionary(call.Arguments);
                FunctionCall fnCall = new()
                {
                    Name = call.Name,
                    Id = call.CallId,
                    Args = argsMap
                };
                Part fnPart = new()
                {
                    FunctionCall = fnCall,
                    ThoughtSignature = call.ThoughtSignature
                };
                parts.Add(fnPart);
            }
        }

        Content content = new()
        {
            Role = "model",
            Parts = parts
        };
        return content;
    }

    private static Content BuildToolContent(AgentChatMessage message)
    {
        Dictionary<string, object> payload = new()
        {
            ["result"] = message.ToolResponse ?? string.Empty
        };
        FunctionResponse fnResponse = new()
        {
            Name = message.ToolName ?? "unknown_tool",
            Response = payload
        };
        Part part = new() { FunctionResponse = fnResponse };
        Content content = new()
        {
            Role = "user",
            Parts = [part]
        };
        return content;
    }

    private static AgentModelTurn MapResponse(
        GenerateContentResponse response
    )
    {
        List<AgentToolCall> calls = new();
        List<Part>? parts = response.Candidates?.FirstOrDefault()
            ?.Content?.Parts;

        if (parts is not null)
        {
            foreach (Part part in parts)
            {
                if (part.FunctionCall is null) continue;
                calls.Add(MapFunctionCall(
                    part.FunctionCall,
                    part.ThoughtSignature
                ));
            }
        }
        else if (response.FunctionCalls is not null)
        {
            foreach (FunctionCall fnCall in response.FunctionCalls)
            {
                calls.Add(MapFunctionCall(fnCall, null));
            }
        }

        TokenUsage? usage = response.UsageMetadata is { } meta
            ? new TokenUsage(
                InputTokens: meta.PromptTokenCount ?? 0,
                OutputTokens: meta.CandidatesTokenCount ?? 0,
                TotalTokens: meta.TotalTokenCount ?? 0
            )
            : null;

        AgentModelTurn turn = new(
            Text: response.Text,
            ToolCalls: calls,
            Usage: usage
        );
        return turn;
    }

    private static AgentToolCall MapFunctionCall(
        FunctionCall fnCall,
        byte[]? thoughtSignature
    )
    {
        string json = JsonSerializer.Serialize(
            fnCall.Args ?? new Dictionary<string, object>()
        );
        using JsonDocument doc = JsonDocument.Parse(json);
        AgentToolCall call = new(
            Name: fnCall.Name ?? "unknown_tool",
            Arguments: doc.RootElement.Clone(),
            CallId: fnCall.Id,
            ThoughtSignature: thoughtSignature
        );
        return call;
    }

    private static Dictionary<string, object>? DeserializeArgsDictionary(
        JsonElement element
    )
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        string raw = element.GetRawText();
        return JsonSerializer.Deserialize<Dictionary<string, object>>(raw);
    }

    #endregion
}
