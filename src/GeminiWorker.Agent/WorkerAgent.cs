using System.Text.Json;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Logging;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Agent;

/// <summary>
/// Executes multi-turn Gemini conversations with safety-checked tool calls.
/// </summary>
public sealed class WorkerAgent : IWorkerAgent
{
    #region Fields

    private readonly IGeminiClientAdapter _client;
    private readonly IReadOnlyDictionary<string, IWorkerTool> _toolsByName;
    private readonly IReadOnlyList<IWorkerTool> _tools;
    private readonly ISafetyPolicy _safetyPolicy;
    private readonly IPersonalityLoader _personalityLoader;
    private readonly WorkerConfig _config;
    private readonly IApiKeyStoreLoader? _keyStoreLoader;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="WorkerAgent"/>.
    /// </summary>
    /// <param name="client">Gemini API client adapter.</param>
    /// <param name="tools">Registered worker tool instances.</param>
    /// <param name="safetyPolicy">Safety policy enforcing tool checks.</param>
    /// <param name="personalityLoader">Loader for personality presets.</param>
    /// <param name="config">Active worker configuration.</param>
    /// <param name="keyStoreLoader">Optional API key store loader.</param>
    public WorkerAgent(
        IGeminiClientAdapter client,
        IReadOnlyList<IWorkerTool> tools,
        ISafetyPolicy safetyPolicy,
        IPersonalityLoader personalityLoader,
        WorkerConfig config,
        IApiKeyStoreLoader? keyStoreLoader = null
    )
    {
        _client = client;
        _tools = tools;
        _safetyPolicy = safetyPolicy;
        _personalityLoader = personalityLoader;
        _config = config;
        _keyStoreLoader = keyStoreLoader;
        _toolsByName = tools.ToDictionary(
            tool => tool.Name,
            StringComparer.OrdinalIgnoreCase
        );
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<AgentRunResult> RunAsync(
        AgentRunRequest request,
        CancellationToken ct = default
    )
    {
        string model = string.IsNullOrWhiteSpace(request.Model)
            ? _config.DefaultModel
            : request.Model;
        string personalityName = string.IsNullOrWhiteSpace(request.Personality)
            ? _config.DefaultPersonality
            : request.Personality;
        PersonalityProfile profile = _personalityLoader.Load(personalityName);

        List<AgentChatMessage> history = new()
        {
            new AgentChatMessage(Role: "user", Text: request.Prompt)
        };
        List<ToolCallRecord> records = new();

        int maxSteps = _config.MaxIterations > 0 ? _config.MaxIterations : 15;

        try
        {
            return await ExecuteLoopAsync(
                model,
                profile,
                request,
                history,
                records,
                maxSteps,
                ct
            );
        }

        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }

        catch (Exception ex)
        {
            string message = $"Agent execution failed: {ex.Message}";
            Log.Err(message);
            AgentRunResult failResult = new(
                Success: false,
                FinalText: string.Empty,
                ModelUsed: model,
                PersonalityUsed: profile.Name,
                ToolCalls: records,
                ErrorMessage: message
            );
            return failResult;
        }
    }

    #endregion

    #region Private Helpers

    private async Task<AgentRunResult> ExecuteLoopAsync(
        string model,
        PersonalityProfile profile,
        AgentRunRequest request,
        List<AgentChatMessage> history,
        List<ToolCallRecord> records,
        int maxSteps,
        CancellationToken ct
    )
    {
        string? resolvedKey = _keyStoreLoader?.ResolveKey(
            "gemini",
            request.ApiKeyId,
            _config.ApiKeysPath
        );
        TokenUsage? totalUsage = null;

        for (int step = 0; step < maxSteps; step++)
        {
            AgentModelTurn turn = await _client.GenerateTurnAsync(
                model,
                profile.SystemInstruction,
                history,
                _tools,
                resolvedKey,
                ct
            );
            if (turn.Usage is not null)
            {
                totalUsage = totalUsage is null
                    ? turn.Usage
                    : totalUsage.Add(turn.Usage);
            }

            if (turn.ToolCalls.Count == 0)
            {
                TokenUsage? finalUsage = AttachCost(model, totalUsage);
                string finalText = turn.Text ?? string.Empty;
                AgentRunResult okResult = new(
                    Success: true,
                    FinalText: finalText,
                    ModelUsed: model,
                    PersonalityUsed: profile.Name,
                    ToolCalls: records,
                    Usage: finalUsage
                );
                return okResult;
            }

            AgentChatMessage modelMsg = new(
                Role: "model",
                Text: turn.Text,
                ToolCalls: turn.ToolCalls
            );
            history.Add(modelMsg);

            await ProcessToolCallsAsync(
                turn.ToolCalls,
                request.SafetyMode,
                history,
                records,
                ct
            );
        }

        string limitMessage =
            $"Reached maximum tool-calling iterations ({maxSteps}).";
        Log.Warn(limitMessage);
        AgentRunResult limitResult = new(
            Success: false,
            FinalText: string.Empty,
            ModelUsed: model,
            PersonalityUsed: profile.Name,
            ToolCalls: records,
            ErrorMessage: limitMessage,
            Usage: AttachCost(model, totalUsage)
        );
        return limitResult;
    }

    private static TokenUsage? AttachCost(string model, TokenUsage? usage)
    {
        if (usage is null) return null;
        decimal? cost = Services.ModelCostEstimator.EstimateUsd(model, usage);
        return usage with { EstimatedCostUsd = cost };
    }

    private async Task ProcessToolCallsAsync(
        IReadOnlyList<AgentToolCall> calls,
        SafetyMode mode,
        List<AgentChatMessage> history,
        List<ToolCallRecord> records,
        CancellationToken ct
    )
    {
        foreach (AgentToolCall call in calls)
        {
            ToolCallRecord record = await ExecuteSingleToolAsync(
                call,
                mode,
                ct
            );
            records.Add(record);

            AgentChatMessage toolMsg = new(
                Role: "tool",
                ToolName: call.Name,
                ToolResponse: record.Output
            );
            history.Add(toolMsg);
        }
    }

    private async Task<ToolCallRecord> ExecuteSingleToolAsync(
        AgentToolCall call,
        SafetyMode mode,
        CancellationToken ct
    )
    {
        string argsJson = call.Arguments.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : call.Arguments.GetRawText();

        if (!_toolsByName.TryGetValue(call.Name, out IWorkerTool? tool))
        {
            string missingMessage = $"Unknown tool '{call.Name}'.";
            Log.Warn(missingMessage);
            ToolCallRecord missingRecord = new(
                ToolName: call.Name,
                ArgumentsJson: argsJson,
                Success: false,
                IsDryRun: false,
                Output: missingMessage
            );
            return missingRecord;
        }

        string summary = tool.DescribeAction(call.Arguments);
        SafetyCheckRequest checkRequest = new(
            ToolName: tool.Name,
            ActionSummary: summary,
            Mode: mode,
            RequiresSafetyCheck: tool.RequiresSafetyCheck
        );
        SafetyDecision decision = await _safetyPolicy.EvaluateAsync(
            checkRequest,
            ct
        );

        if (!decision.Allowed)
        {
            ToolCallRecord deniedRecord = new(
                ToolName: tool.Name,
                ArgumentsJson: argsJson,
                Success: decision.IsDryRun,
                IsDryRun: decision.IsDryRun,
                Output: decision.Reason
            );
            return deniedRecord;
        }

        ToolExecutionResult execResult = await tool.ExecuteAsync(
            call.Arguments,
            ct
        );
        string outputText = execResult.Success
            ? execResult.Output
            : execResult.ErrorMessage ?? execResult.Output;
        ToolCallRecord resultRecord = new(
            ToolName: tool.Name,
            ArgumentsJson: argsJson,
            Success: execResult.Success,
            IsDryRun: execResult.IsDryRun,
            Output: outputText
        );
        return resultRecord;
    }

    #endregion
}
