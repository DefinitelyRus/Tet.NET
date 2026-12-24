using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Agent.Services;
using GeminiWorker.Cli.Modes;
using GeminiWorker.Cli.Parsing;
using GeminiWorker.Core.Models;
using Xunit;

namespace GeminiWorker.Tests;

/// <summary>
/// Unit tests for batch and parallel task execution.
/// </summary>
public sealed class BatchWorkerRunnerTests
{
    private sealed class FakeWorkerAgent : IWorkerAgent
    {
        private readonly Func<
            AgentRunRequest,
            CancellationToken,
            Task<AgentRunResult>
        > _handler;

        public FakeWorkerAgent(
            Func<
                AgentRunRequest,
                CancellationToken,
                Task<AgentRunResult>
            > handler
        )
        {
            _handler = handler;
        }

        public Task<AgentRunResult> RunAsync(
            AgentRunRequest request,
            CancellationToken ct = default
        ) => _handler(request, ct);
    }

    /// <summary>
    /// Verifies that results preserve request order and respect MaxConcurrency.
    /// </summary>
    [Fact]
    public async Task RunAsync_PreservesOrderAndRespectsMaxConcurrency()
    {
        int active = 0;
        int peak = 0;
        object gate = new();

        FakeWorkerAgent agent = new(async (req, ct) =>
        {
            lock (gate)
            {
                active++;
                if (active > peak) peak = active;
            }

            await Task.Delay(40, ct);

            lock (gate)
            {
                active--;
            }

            return new AgentRunResult(
                true,
                $"done:{req.Prompt}",
                "gemini-2.5-flash",
                "concise",
                Array.Empty<ToolCallRecord>(),
                null
            );
        });

        BatchWorkerRunner runner = new(agent);
        BatchRunRequest request = new(
            Items: new[]
            {
                new BatchRunItem("p1", Id: "a"),
                new BatchRunItem("p2", Id: "b"),
                new BatchRunItem("p3", Id: "c"),
                new BatchRunItem("p4", Id: "d"),
                new BatchRunItem("p5", Id: "e")
            },
            MaxConcurrency: 2
        );

        BatchRunResult result = await runner.RunAsync(request);

        Assert.Equal(5, result.TotalCount);
        Assert.Equal(5, result.SucceededCount);
        Assert.Equal(0, result.FailedCount);
        Assert.InRange(peak, 1, 2);
        Assert.Equal("done:p1", result.Results[0].FinalText);
        Assert.Equal("a", result.Results[0].Id);
        Assert.Equal("done:p5", result.Results[4].FinalText);
    }

    /// <summary>
    /// Verifies that exceptions and per-task timeouts are isolated per item.
    /// </summary>
    [Fact]
    public async Task RunAsync_IsolatesExceptionsAndTimeouts()
    {
        FakeWorkerAgent agent = new(async (req, ct) =>
        {
            if (req.Prompt == "boom")
            {
                throw new InvalidOperationException("unexpected failure");
            }
            if (req.Prompt == "slow")
            {
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
            return new AgentRunResult(
                true,
                "ok",
                "gemini-2.5-flash",
                "concise",
                Array.Empty<ToolCallRecord>(),
                null
            );
        });

        BatchWorkerRunner runner = new(agent);
        BatchRunRequest request = new(
            Items: new[]
            {
                new BatchRunItem("fast"),
                new BatchRunItem("boom"),
                new BatchRunItem("slow", TimeoutSeconds: 1)
            },
            MaxConcurrency: 3
        );

        BatchRunResult result = await runner.RunAsync(request);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(1, result.SucceededCount);
        Assert.Equal(2, result.FailedCount);
        Assert.True(result.Results[0].Success);
        Assert.False(result.Results[1].Success);
        Assert.Contains("unexpected failure", result.Results[1].ErrorMessage);
        Assert.False(result.Results[2].Success);
        Assert.Contains("timed out", result.Results[2].ErrorMessage);
    }

    /// <summary>
    /// Verifies JSON array and newline-delimited text parsing in BatchRunner.
    /// </summary>
    [Fact]
    public void ParseItems_SupportsJsonAndTextLines()
    {
        string json = """
        [
          "first task",
          { "id": "t2", "prompt": "second task", "timeoutSeconds": 10 }
        ]
        """;
        IReadOnlyList<BatchRunItem> jsonItems = BatchRunner.ParseItems(json);
        Assert.Equal(2, jsonItems.Count);
        Assert.Equal("first task", jsonItems[0].Prompt);
        Assert.Equal("t2", jsonItems[1].Id);
        Assert.Equal(10, jsonItems[1].TimeoutSeconds);

        string text = """
        # comment
        task one

        task two
        """;
        IReadOnlyList<BatchRunItem> textItems = BatchRunner.ParseItems(text);
        Assert.Equal(2, textItems.Count);
        Assert.Equal("task one", textItems[0].Prompt);
        Assert.Equal("task two", textItems[1].Prompt);
    }

    /// <summary>
    /// Verifies CLI argument parsing for batch flags.
    /// </summary>
    [Fact]
    public void CliArgumentsParser_ParsesBatchFlags()
    {
        CliOptions options = CliArgumentsParser.Parse(
            [
                "--batch", "tasks.json",
                "--max-concurrency", "6",
                "--timeout", "30"
            ]
        );

        Assert.Null(options.ErrorMessage);
        Assert.Equal("tasks.json", options.BatchPath);
        Assert.Equal(6, options.MaxConcurrency);
        Assert.Equal(30, options.TimeoutSeconds);
    }
}
