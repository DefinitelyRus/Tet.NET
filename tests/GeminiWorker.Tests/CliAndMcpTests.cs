using System.Text.Json;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Cli.Modes;
using GeminiWorker.Cli.Parsing;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Safety;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for CLI argument parsing and MCP JSON-RPC handling.
/// </summary>
public sealed class CliAndMcpTests
{
    #region Helper Types

    private sealed class StubAgent : IWorkerAgent
    {
        public Task<AgentRunResult> RunAsync(
            AgentRunRequest request,
            CancellationToken ct = default
        )
        {
            AgentRunResult ok = new(
                Success: true,
                FinalText: $"delegated:{request.Prompt}",
                ModelUsed: request.Model ?? "default",
                PersonalityUsed: request.Personality ?? "concise",
                ToolCalls: []
            );
            return Task.FromResult(ok);
        }
    }

    private sealed class StubCheckedTool : IWorkerTool
    {
        public string Name => "stub_checked";
        public string Description => "Checked stub tool.";
        public bool RequiresSafetyCheck => true;
        public JsonElement ParametersSchema =>
            JsonSchemaHelper.ParseSchema("{\"type\":\"object\"}");

        public string DescribeAction(JsonElement arguments) => "stub action";

        public Task<ToolExecutionResult> ExecuteAsync(
            JsonElement arguments,
            CancellationToken ct = default
        )
        {
            ToolExecutionResult ok = new(Success: true, Output: "executed");
            return Task.FromResult(ok);
        }
    }

    private sealed class DenyPrompt : IConfirmationPrompt
    {
        public Task<bool> ConfirmAsync(
            string toolName,
            string actionSummary,
            CancellationToken ct = default
        )
        {
            return Task.FromResult(false);
        }
    }

    #endregion

    #region Tests

    /// <summary>
    /// Verifies CLI flags and positional prompt parse properly.
    /// </summary>
    [Fact]
    public void CliArgumentsParser_ParsesFlagsAndPrompt()
    {
        string[] args =
        [
            "check",
            "status",
            "--model",
            "gemini-2.5-pro",
            "--personality",
            "coder",
            "--json",
            "--dry-run"
        ];

        CliOptions options = CliArgumentsParser.Parse(args);

        Assert.Null(options.ErrorMessage);
        Assert.Equal("check status", options.Prompt);
        Assert.Equal("gemini-2.5-pro", options.Model);
        Assert.Equal("coder", options.Personality);
        Assert.True(options.JsonOutput);
        Assert.Equal(SafetyMode.DryRun, options.SafetyMode);
    }

    /// <summary>
    /// Verifies MCP server handles initialize, tools/list, and tools/call.
    /// </summary>
    [Fact]
    public async Task McpServerRunner_HandlesCoreRequestsInDryRun()
    {
        string input = string.Join(
            '\n',
            [
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\"}",
                "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}",
                "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\"," +
                    "\"params\":{\"name\":\"stub_checked\",\"arguments\":{}}}"
            ]
        );
        using StringReader reader = new(input);
        using StringWriter writer = new();
        WorkerConfig config = new();
        PatternSafetyPolicy policy = new(config, new DenyPrompt());
        McpServerRunner server = new(
            new StubAgent(),
            [new StubCheckedTool()],
            policy,
            SafetyMode.DryRun,
            reader,
            writer
        );

        int exitCode = await server.RunAsync();
        string[] lines = writer.ToString()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(0, exitCode);
        Assert.Equal(3, lines.Length);
        Assert.Contains("protocolVersion", lines[0]);
        Assert.Contains("delegate_task", lines[1]);
        Assert.Contains("stub_checked", lines[1]);
        Assert.Contains("[DRY-RUN]", lines[2]);
    }

    #endregion
}
