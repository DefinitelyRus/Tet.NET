using System.Text.Json;
using GeminiWorker.Agent;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Safety;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests verifying multi-turn tool execution in <see cref="WorkerAgent"/>.
/// </summary>
public sealed class WorkerAgentTests
{
    #region Helper Types

    private sealed class FakeGeminiClient : IGeminiClientAdapter
    {
        private readonly Queue<AgentModelTurn> _turns;

        public string? LastModel { get; private set; }
        public string? LastInstruction { get; private set; }

        public FakeGeminiClient(IEnumerable<AgentModelTurn> turns)
        {
            _turns = new Queue<AgentModelTurn>(turns);
        }

        public Task<AgentModelTurn> GenerateTurnAsync(
            string model,
            string systemInstruction,
            IReadOnlyList<AgentChatMessage> messages,
            IReadOnlyList<IWorkerTool> tools,
            string? apiKeyOverride = null,
            CancellationToken ct = default
        )
        {
            LastModel = model;
            LastInstruction = systemInstruction;
            return Task.FromResult(_turns.Dequeue());
        }
    }

    private sealed class FakeTool : IWorkerTool
    {
        public bool WasExecuted { get; private set; }

        public string Name => "fake_action";
        public string Description => "Fake checked tool.";
        public bool RequiresSafetyCheck => true;
        public JsonElement ParametersSchema =>
            JsonSchemaHelper.ParseSchema("{}");

        public string DescribeAction(JsonElement arguments) => "fake op";

        public Task<ToolExecutionResult> ExecuteAsync(
            JsonElement arguments,
            CancellationToken ct = default
        )
        {
            WasExecuted = true;
            ToolExecutionResult ok = new(Success: true, Output: "done");
            return Task.FromResult(ok);
        }
    }

    private sealed class FixedPersonalityLoader : IPersonalityLoader
    {
        public IReadOnlyList<string> ListNames() => ["coder"];

        public PersonalityProfile Load(string name)
        {
            PersonalityProfile profile = new(
                Name: name,
                SystemInstruction: $"Instruction for {name}",
                SourcePath: "memory"
            );
            return profile;
        }
    }

    private sealed class AllowPrompt : IConfirmationPrompt
    {
        public Task<bool> ConfirmAsync(
            string toolName,
            string actionSummary,
            CancellationToken ct = default
        )
        {
            return Task.FromResult(true);
        }
    }

    #endregion

    #region Tests

    /// <summary>
    /// Verifies tool-calling loop executes tool and returns final model text.
    /// </summary>
    [Fact]
    public async Task RunAsync_ToolCallLoop_ExecutesAndCompletes()
    {
        AgentToolCall call = new(
            Name: "fake_action",
            Arguments: JsonSchemaHelper.ParseSchema("{}")
        );
        FakeGeminiClient client = new(
            [
                new AgentModelTurn(Text: null, ToolCalls: [call]),
                new AgentModelTurn(Text: "All done.", ToolCalls: [])
            ]
        );
        FakeTool tool = new();
        WorkerConfig config = new();
        PatternSafetyPolicy policy = new(config, new AllowPrompt());
        WorkerAgent agent = new(
            client,
            [tool],
            policy,
            new FixedPersonalityLoader(),
            config
        );

        AgentRunRequest request = new(
            Prompt: "Run fake tool",
            Model: "gemini-2.5-flash-lite",
            Personality: "coder",
            SafetyMode: SafetyMode.AutoApprove
        );
        AgentRunResult result = await agent.RunAsync(request);

        Assert.True(result.Success);
        Assert.True(tool.WasExecuted);
        Assert.Equal("All done.", result.FinalText);
        Assert.Equal("gemini-2.5-flash-lite", client.LastModel);
        Assert.Equal("Instruction for coder", client.LastInstruction);
        Assert.Single(result.ToolCalls);
    }

    /// <summary>
    /// Verifies DryRun intercepts checked tools without executing them.
    /// </summary>
    [Fact]
    public async Task RunAsync_DryRun_SkipsToolExecution()
    {
        AgentToolCall call = new(
            Name: "fake_action",
            Arguments: JsonSchemaHelper.ParseSchema("{}")
        );
        FakeGeminiClient client = new(
            [
                new AgentModelTurn(Text: null, ToolCalls: [call]),
                new AgentModelTurn(Text: "Previewed.", ToolCalls: [])
            ]
        );
        FakeTool tool = new();
        WorkerConfig config = new();
        PatternSafetyPolicy policy = new(config, new AllowPrompt());
        WorkerAgent agent = new(
            client,
            [tool],
            policy,
            new FixedPersonalityLoader(),
            config
        );

        AgentRunRequest request = new(
            Prompt: "Preview tool",
            SafetyMode: SafetyMode.DryRun
        );
        AgentRunResult result = await agent.RunAsync(request);

        Assert.True(result.Success);
        Assert.False(tool.WasExecuted);
        Assert.True(result.ToolCalls[0].IsDryRun);
        Assert.Contains("[DRY-RUN]", result.ToolCalls[0].Output);
    }

    #endregion
}
