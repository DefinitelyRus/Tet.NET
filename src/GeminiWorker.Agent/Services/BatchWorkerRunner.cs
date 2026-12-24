using System.Diagnostics;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Agent.Services;

/// <summary>
/// Executes multiple independent agent tasks concurrently with bounded
/// parallelism and per-task timeouts.
/// </summary>
public sealed class BatchWorkerRunner
{
    #region Fields

    private readonly IWorkerAgent _agent;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="BatchWorkerRunner"/>.
    /// </summary>
    /// <param name="agent">Worker agent used to execute each task.</param>
    public BatchWorkerRunner(IWorkerAgent agent)
    {
        _agent = agent;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Runs all items in <paramref name="request"/> concurrently up to
    /// <see cref="BatchRunRequest.MaxConcurrency"/>.
    /// </summary>
    /// <param name="request">Batch execution parameters.</param>
    /// <param name="ct">Outer cancellation token.</param>
    /// <returns>
    /// Aggregated batch result with per-item outcomes in request order.
    /// </returns>
    public async Task<BatchRunResult> RunAsync(
        BatchRunRequest request,
        CancellationToken ct = default
    )
    {
        Stopwatch batchWatch = Stopwatch.StartNew();
        int count = request.Items.Count;
        if (count == 0)
        {
            return new BatchRunResult(
                0,
                0,
                0,
                0,
                Array.Empty<BatchItemResult>()
            );
        }

        int maxConcurrency = Math.Max(1, request.MaxConcurrency);
        using SemaphoreSlim gate = new(maxConcurrency, maxConcurrency);
        BatchItemResult[] results = new BatchItemResult[count];

        Task[] tasks = new Task[count];
        for (int i = 0; i < count; i++)
        {
            int index = i;
            BatchRunItem item = request.Items[i];
            tasks[i] = RunItemAsync(index, item, request, gate, results, ct);
        }

        await Task.WhenAll(tasks);
        batchWatch.Stop();

        int succeeded = 0;
        TokenUsage? totalUsage = null;
        for (int i = 0; i < count; i++)
        {
            if (results[i].Success) succeeded++;
            if (results[i].Usage is { } itemUsage)
            {
                totalUsage = totalUsage is null
                    ? itemUsage
                    : totalUsage.Add(itemUsage);
            }
        }

        return new BatchRunResult(
            TotalCount: count,
            SucceededCount: succeeded,
            FailedCount: count - succeeded,
            ElapsedMs: batchWatch.ElapsedMilliseconds,
            Results: results,
            TotalUsage: totalUsage
        );
    }

    #endregion

    #region Private Helpers

    private async Task RunItemAsync(
        int index,
        BatchRunItem item,
        BatchRunRequest request,
        SemaphoreSlim gate,
        BatchItemResult[] results,
        CancellationToken ct
    )
    {
        await gate.WaitAsync(ct);
        Stopwatch itemWatch = Stopwatch.StartNew();
        try
        {
            int? timeoutSec =
                item.TimeoutSeconds ?? request.DefaultTimeoutSeconds;
            using CancellationTokenSource? timeoutCts = timeoutSec is > 0
                ? CancellationTokenSource.CreateLinkedTokenSource(ct)
                : null;
            if (timeoutCts is not null && timeoutSec is > 0)
            {
                timeoutCts.CancelAfter(
                    TimeSpan.FromSeconds(timeoutSec.Value)
                );
            }

            CancellationToken effectiveCt = timeoutCts?.Token ?? ct;
            AgentRunRequest agentRequest = new(
                Prompt: item.Prompt,
                Model: item.Model ?? request.DefaultModel,
                Personality: item.Personality ?? request.DefaultPersonality,
                SafetyMode: request.SafetyMode,
                WorkingDirectory:
                    item.WorkingDirectory ?? request.DefaultWorkingDirectory,
                ApiKeyId: item.ApiKeyId ?? request.DefaultApiKeyId
            );

            AgentRunResult result = await _agent.RunAsync(
                agentRequest,
                effectiveCt
            );
            itemWatch.Stop();

            results[index] = new BatchItemResult(
                Index: index,
                Id: item.Id,
                Prompt: item.Prompt,
                Success: result.Success,
                FinalText: result.FinalText,
                ErrorMessage: result.ErrorMessage,
                ElapsedMs: itemWatch.ElapsedMilliseconds,
                Usage: result.Usage
            );
        }

        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            itemWatch.Stop();
            int? timeoutSec =
                item.TimeoutSeconds ?? request.DefaultTimeoutSeconds;
            results[index] = new BatchItemResult(
                Index: index,
                Id: item.Id,
                Prompt: item.Prompt,
                Success: false,
                FinalText: string.Empty,
                ErrorMessage: $"Task timed out after {timeoutSec}s.",
                ElapsedMs: itemWatch.ElapsedMilliseconds
            );
        }

        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            itemWatch.Stop();
            results[index] = new BatchItemResult(
                Index: index,
                Id: item.Id,
                Prompt: item.Prompt,
                Success: false,
                FinalText: string.Empty,
                ErrorMessage: ex.Message,
                ElapsedMs: itemWatch.ElapsedMilliseconds
            );
        }
        finally
        {
            gate.Release();
        }
    }

    #endregion
}
