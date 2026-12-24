using System.Text.Json;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Logging;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Cli.Modes;

/// <summary>
/// Implements a stdio JSON-RPC 2.0 MCP server exposing delegate_task and
/// all registered worker tools.
/// </summary>
public sealed class McpServerRunner
{
    #region Constants

    private const string ProtocolVersion = "2024-11-05";
    private const string DelegateToolName = "delegate_task";
    private const string BatchDelegateToolName = "batch_delegate";

    #endregion

    #region Fields

    private readonly IWorkerAgent _agent;
    private readonly IReadOnlyList<IWorkerTool> _tools;
    private readonly IReadOnlyDictionary<string, IWorkerTool> _toolsByName;
    private readonly ISafetyPolicy _safetyPolicy;
    private readonly SafetyMode _defaultSafetyMode;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="McpServerRunner"/>.
    /// </summary>
    /// <param name="agent">Configured worker agent orchestrator.</param>
    /// <param name="tools">Registered worker tools.</param>
    /// <param name="safetyPolicy">Safety policy for direct tool calls.</param>
    /// <param name="defaultSafetyMode">Default safety mode.</param>
    /// <param name="input">JSON-RPC input reader (stdin in production).</param>
    /// <param name="output">JSON-RPC output writer (stdout).</param>
    public McpServerRunner(
        IWorkerAgent agent,
        IReadOnlyList<IWorkerTool> tools,
        ISafetyPolicy safetyPolicy,
        SafetyMode defaultSafetyMode,
        TextReader input,
        TextWriter output
    )
    {
        _agent = agent;
        _tools = tools;
        _safetyPolicy = safetyPolicy;
        _defaultSafetyMode = defaultSafetyMode;
        _input = input;
        _output = output;
        _toolsByName = tools.ToDictionary(
            tool => tool.Name,
            StringComparer.OrdinalIgnoreCase
        );
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Reads newline-delimited JSON-RPC messages until EOF or cancellation.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Process exit code (0 on clean shutdown).</returns>
    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            string? line = await _input.ReadLineAsync(ct);
            if (line is null) break;
            if (string.IsNullOrWhiteSpace(line)) continue;

            await HandleLineAsync(line, ct);
        }

        return 0;
    }

    #endregion

    #region Private Helpers

    private async Task HandleLineAsync(string line, CancellationToken ct)
    {
        JsonDocument? doc = null;
        try
        {
            doc = JsonDocument.Parse(line);
            JsonElement root = doc.RootElement;
            string? method = JsonSchemaHelper.GetString(root, "method");
            bool hasId = root.TryGetProperty("id", out JsonElement idElement);
            object? idValue = hasId ? CloneId(idElement) : null;

            if (method is null)
            {
                if (hasId) await WriteErrorAsync(idValue, -32600, "No method.");
                return;
            }

            if (method == "notifications/initialized") return;

            if (!hasId) return;

            JsonElement paramsEl = root.TryGetProperty(
                "params",
                out JsonElement p
            )
                ? p
                : default;

            await DispatchRequestAsync(idValue, method, paramsEl, ct);
        }

        catch (Exception ex)
        {
            Log.Err($"MCP error: {ex.Message}");
            await WriteErrorAsync(null, -32700, ex.Message);
        }

        finally
        {
            doc?.Dispose();
        }
    }

    private async Task DispatchRequestAsync(
        object? id,
        string method,
        JsonElement paramsEl,
        CancellationToken ct
    )
    {
        switch (method)
        {
            case "initialize":
                await WriteInitializeAsync(id);
                break;

            case "ping":
                await WriteResultAsync(id, new Dictionary<string, object>());
                break;

            case "tools/list":
                await WriteToolsListAsync(id);
                break;

            case "tools/call":
                await HandleToolCallAsync(id, paramsEl, ct);
                break;

            default:
                string unknown = $"Unknown method '{method}'.";
                await WriteErrorAsync(id, -32601, unknown);
                break;
        }
    }

    private Task WriteInitializeAsync(object? id)
    {
        Dictionary<string, object> result = new()
        {
            ["protocolVersion"] = ProtocolVersion,
            ["capabilities"] = new Dictionary<string, object>
            {
                ["tools"] = new Dictionary<string, object>()
            },
            ["serverInfo"] = new Dictionary<string, object>
            {
                ["name"] = "gemini-worker-agent",
                ["version"] = "1.0.0"
            }
        };
        return WriteResultAsync(id, result);
    }

    private Task WriteToolsListAsync(object? id)
    {
        List<Dictionary<string, object>> list = new()
        {
            BuildDelegateToolEntry(),
            BuildBatchDelegateToolEntry()
        };

        foreach (IWorkerTool tool in _tools)
        {
            Dictionary<string, object> entry = new()
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["inputSchema"] = tool.ParametersSchema
            };
            list.Add(entry);
        }

        Dictionary<string, object> result = new() { ["tools"] = list };
        return WriteResultAsync(id, result);
    }

    private async Task HandleToolCallAsync(
        object? id,
        JsonElement paramsEl,
        CancellationToken ct
    )
    {
        string name = JsonSchemaHelper.GetString(
            paramsEl,
            "name",
            string.Empty
        );
        JsonElement args = paramsEl.TryGetProperty(
            "arguments",
            out JsonElement a
        )
            ? a
            : JsonSchemaHelper.ParseSchema("{}");

        if (string.Equals(name, DelegateToolName, StringComparison.Ordinal))
        {
            await HandleDelegateTaskAsync(id, args, ct);
            return;
        }

        if (
            string.Equals(name, BatchDelegateToolName, StringComparison.Ordinal)
        )
        {
            await HandleBatchDelegateAsync(id, args, ct);
            return;
        }

        if (!_toolsByName.TryGetValue(name, out IWorkerTool? tool))
        {
            await WriteToolResponseAsync(id, $"Unknown tool '{name}'.", true);
            return;
        }

        string summary = tool.DescribeAction(args);
        SafetyCheckRequest check = new(
            ToolName: tool.Name,
            ActionSummary: summary,
            Mode: _defaultSafetyMode,
            RequiresSafetyCheck: tool.RequiresSafetyCheck
        );
        SafetyDecision decision = await _safetyPolicy.EvaluateAsync(check, ct);
        if (!decision.Allowed)
        {
            bool isError = !decision.IsDryRun;
            await WriteToolResponseAsync(id, decision.Reason, isError);
            return;
        }

        ToolExecutionResult execResult = await tool.ExecuteAsync(args, ct);
        string text = execResult.Success
            ? execResult.Output
            : execResult.ErrorMessage ?? execResult.Output;
        await WriteToolResponseAsync(id, text, !execResult.Success);
    }

    private async Task HandleDelegateTaskAsync(
        object? id,
        JsonElement args,
        CancellationToken ct
    )
    {
        string prompt = JsonSchemaHelper.GetString(
            args,
            "prompt",
            string.Empty
        );
        string? model = JsonSchemaHelper.GetString(args, "model");
        string? personality = JsonSchemaHelper.GetString(args, "personality");
        string? apiKeyId = JsonSchemaHelper.GetString(args, "apiKeyId");
        string? rawMode = JsonSchemaHelper.GetString(args, "safetyMode");
        SafetyMode mode = ParseSafetyMode(rawMode, _defaultSafetyMode);

        AgentRunRequest request = new(
            Prompt: prompt,
            Model: model,
            Personality: personality,
            SafetyMode: mode,
            ApiKeyId: apiKeyId
        );
        AgentRunResult result = await _agent.RunAsync(request, ct);
        string payload = result.Success
            ? result.FinalText
            : result.ErrorMessage ?? "Delegated task failed.";
        await WriteToolResponseAsync(id, payload, !result.Success);
    }

    private async Task HandleBatchDelegateAsync(
        object? id,
        JsonElement args,
        CancellationToken ct
    )
    {
        if (!args.TryGetProperty("tasks", out JsonElement tasksEl)
            || tasksEl.ValueKind != JsonValueKind.Array)
        {
            await WriteToolResponseAsync(id, "Missing 'tasks' array.", true);
            return;
        }

        List<BatchRunItem> items = new();
        foreach (JsonElement el in tasksEl.EnumerateArray())
        {
            if (el.ValueKind == JsonValueKind.String)
            {
                string? text = el.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    items.Add(new BatchRunItem(text));
                }
                continue;
            }

            if (el.ValueKind == JsonValueKind.Object)
            {
                string prompt = JsonSchemaHelper.GetString(
                    el,
                    "prompt",
                    string.Empty
                );
                if (string.IsNullOrWhiteSpace(prompt)) continue;

                int? itemTimeout = el.TryGetProperty(
                    "timeoutSeconds",
                    out JsonElement toEl
                ) && toEl.TryGetInt32(out int t)
                    ? t
                    : null;

                items.Add(new BatchRunItem(
                    Prompt: prompt,
                    Id: JsonSchemaHelper.GetString(el, "id"),
                    Model: JsonSchemaHelper.GetString(el, "model"),
                    Personality: JsonSchemaHelper.GetString(
                        el,
                        "personality"
                    ),
                    WorkingDirectory: JsonSchemaHelper.GetString(
                        el,
                        "workingDirectory"
                    ),
                    ApiKeyId: JsonSchemaHelper.GetString(el, "apiKeyId"),
                    TimeoutSeconds: itemTimeout
                ));
            }
        }

        if (items.Count == 0)
        {
            await WriteToolResponseAsync(id, "No valid tasks provided.", true);
            return;
        }

        int maxConcurrency = args.TryGetProperty(
            "maxConcurrency",
            out JsonElement mcEl
        ) && mcEl.TryGetInt32(out int mc)
            ? Math.Max(1, mc)
            : 4;
        int? timeoutSeconds = args.TryGetProperty(
            "timeoutSeconds",
            out JsonElement tsEl
        ) && tsEl.TryGetInt32(out int ts)
            ? ts
            : null;
        string? rawMode = JsonSchemaHelper.GetString(args, "safetyMode");
        SafetyMode mode = ParseSafetyMode(rawMode, _defaultSafetyMode);

        GeminiWorker.Agent.Services.BatchWorkerRunner runner = new(_agent);
        BatchRunRequest request = new(
            Items: items,
            MaxConcurrency: maxConcurrency,
            DefaultTimeoutSeconds: timeoutSeconds,
            SafetyMode: mode
        );

        BatchRunResult result = await runner.RunAsync(request, ct);
        string json = JsonSerializer.Serialize(result, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        await WriteToolResponseAsync(
            id,
            json,
            result.FailedCount == result.TotalCount
        );
    }

    private static Dictionary<string, object> BuildBatchDelegateToolEntry()
    {
        Dictionary<string, object> props = new()
        {
            ["tasks"] = new Dictionary<string, object>
            {
                ["type"] = "array",
                ["description"] =
                    "List of task prompts or task objects "
                    + "({prompt, id, model})."
            },
            ["maxConcurrency"] = new Dictionary<string, object>
            {
                ["type"] = "integer",
                ["description"] = "Maximum concurrent tasks (default 4)."
            },
            ["timeoutSeconds"] = new Dictionary<string, object>
            {
                ["type"] = "integer",
                ["description"] =
                    "Optional default per-task timeout in seconds."
            },
            ["safetyMode"] = JsonSchemaHelper.StringProp(
                "Optional safety mode override.",
                ["standard", "auto", "dry-run", "unrestricted"]
            )
        };
        return new Dictionary<string, object>
        {
            ["name"] = BatchDelegateToolName,
            ["description"] =
                "Execute multiple independent tasks in parallel.",
            ["inputSchema"] = JsonSchemaHelper.BuildObjectSchema(
                props,
                ["tasks"]
            )
        };
    }

    private static Dictionary<string, object> BuildDelegateToolEntry()
    {
        Dictionary<string, object> props = new()
        {
            ["prompt"] = JsonSchemaHelper.StringProp(
                "Task prompt to delegate to the Gemini worker agent."
            ),
            ["model"] = JsonSchemaHelper.StringProp(
                "Optional Gemini model override."
            ),
            ["personality"] = JsonSchemaHelper.StringProp(
                "Optional personality preset name."
            ),
            ["apiKeyId"] = JsonSchemaHelper.StringProp(
                "Optional API key entry ID from api-keys.json."
            ),
            ["safetyMode"] = JsonSchemaHelper.StringProp(
                "Optional safety mode override.",
                ["standard", "auto", "dry-run", "unrestricted"]
            )
        };
        JsonElement schema = JsonSchemaHelper.BuildObjectSchema(
            props,
            ["prompt"]
        );
        Dictionary<string, object> entry = new()
        {
            ["name"] = DelegateToolName,
            ["description"] =
                "Delegates an elementary task to the Gemini worker agent.",
            ["inputSchema"] = schema
        };
        return entry;
    }

    private Task WriteToolResponseAsync(object? id, string text, bool isError)
    {
        Dictionary<string, object> contentItem = new()
        {
            ["type"] = "text",
            ["text"] = text
        };
        Dictionary<string, object> result = new()
        {
            ["content"] = new[] { contentItem },
            ["isError"] = isError
        };
        return WriteResultAsync(id, result);
    }

    private async Task WriteResultAsync(object? id, object result)
    {
        Dictionary<string, object?> envelope = new()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["result"] = result
        };
        string json = JsonSerializer.Serialize(envelope);
        await _output.WriteLineAsync(json);
        await _output.FlushAsync();
    }

    private async Task WriteErrorAsync(object? id, int code, string message)
    {
        Dictionary<string, object?> envelope = new()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["error"] = new Dictionary<string, object>
            {
                ["code"] = code,
                ["message"] = message
            }
        };
        string json = JsonSerializer.Serialize(envelope);
        await _output.WriteLineAsync(json);
        await _output.FlushAsync();
    }

    private static object? CloneId(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Number when element.TryGetInt64(out long n) => n,
            JsonValueKind.String => element.GetString(),
            _ => null
        };
    }

    private static SafetyMode ParseSafetyMode(
        string? raw,
        SafetyMode fallback
    )
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        return raw.ToLowerInvariant() switch
        {
            "standard" => SafetyMode.Standard,
            "auto" => SafetyMode.AutoApprove,
            "auto-approve" => SafetyMode.AutoApprove,
            "dry-run" => SafetyMode.DryRun,
            "dryrun" => SafetyMode.DryRun,
            "unrestricted" => SafetyMode.Unrestricted,
            _ => fallback
        };
    }

    #endregion
}
