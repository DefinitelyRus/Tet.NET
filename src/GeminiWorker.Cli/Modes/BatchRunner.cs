using System.Text.Json;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Agent.Services;
using GeminiWorker.Cli.Parsing;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Cli.Modes;

/// <summary>
/// Executes a batch of independent prompts concurrently from a file.
/// </summary>
public sealed class BatchRunner
{
    #region Constants

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    #endregion

    #region Fields

    private readonly BatchWorkerRunner _batchRunner;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="BatchRunner"/>.
    /// </summary>
    /// <param name="agent">Configured worker agent instance.</param>
    public BatchRunner(IWorkerAgent agent)
    {
        _batchRunner = new BatchWorkerRunner(agent);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Loads tasks from <see cref="CliOptions.BatchPath"/>, runs them in
    /// parallel, and writes the results.
    /// </summary>
    /// <param name="options">Parsed command-line options.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>0 if all tasks succeeded, 1 otherwise.</returns>
    public async Task<int> RunAsync(
        CliOptions options,
        CancellationToken ct = default
    )
    {
        string path = options.BatchPath ?? string.Empty;
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"Error: Batch file not found: '{path}'.");
            return 1;
        }

        string raw = await File.ReadAllTextAsync(path, ct);
        IReadOnlyList<BatchRunItem> items = ParseItems(raw);
        if (items.Count == 0)
        {
            Console.Error.WriteLine("Error: Batch file contains no tasks.");
            return 1;
        }

        BatchRunRequest request = new(
            Items: items,
            MaxConcurrency: options.MaxConcurrency,
            DefaultTimeoutSeconds: options.TimeoutSeconds,
            SafetyMode: options.SafetyMode,
            DefaultModel: options.Model,
            DefaultPersonality: options.Personality,
            DefaultWorkingDirectory: options.WorkingDirectory,
            DefaultApiKeyId: options.ApiKeyId
        );

        BatchRunResult result = await _batchRunner.RunAsync(request, ct);
        if (options.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
            return result.FailedCount == 0 ? 0 : 1;
        }

        foreach (BatchItemResult item in result.Results)
        {
            string label = item.Id ?? $"#{item.Index + 1}";
            string status = item.Success ? "OK" : "FAIL";
            Console.WriteLine($"[{status}] {label} ({item.ElapsedMs}ms)");
            Console.WriteLine(
                item.Success ? item.FinalText : item.ErrorMessage
            );
            Console.WriteLine();
        }

        Console.WriteLine(
            $"Done {result.SucceededCount}/{result.TotalCount} in "
            + $"{result.ElapsedMs}ms."
        );
        return result.FailedCount == 0 ? 0 : 1;
    }

    /// <summary>
    /// Parses a JSON array or newline-delimited prompts into
    /// <see cref="BatchRunItem"/>s.
    /// </summary>
    /// <param name="raw">Raw file content.</param>
    /// <returns>Parsed list of batch items.</returns>
    public static IReadOnlyList<BatchRunItem> ParseItems(string raw)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return Array.Empty<BatchRunItem>();
        }

        if (trimmed.StartsWith('['))
        {
            using JsonDocument doc = JsonDocument.Parse(trimmed);
            List<BatchRunItem> items = new();
            foreach (JsonElement el in doc.RootElement.EnumerateArray())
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
                    string prompt = el.TryGetProperty(
                        "prompt",
                        out JsonElement p
                    )
                        ? p.GetString() ?? string.Empty
                        : string.Empty;
                    if (string.IsNullOrWhiteSpace(prompt)) continue;

                    items.Add(new BatchRunItem(
                        Prompt: prompt,
                        Id: GetOptionalString(el, "id"),
                        Model: GetOptionalString(el, "model"),
                        Personality: GetOptionalString(el, "personality"),
                        WorkingDirectory: GetOptionalString(
                            el,
                            "workingDirectory"
                        ),
                        ApiKeyId: GetOptionalString(el, "apiKeyId"),
                        TimeoutSeconds: GetOptionalInt(el, "timeoutSeconds")
                    ));
                }
            }
            return items;
        }

        return trimmed
            .Split(
                ['\r', '\n'],
                StringSplitOptions.RemoveEmptyEntries
                | StringSplitOptions.TrimEntries
            )
            .Where(line => !line.StartsWith('#'))
            .Select(line => new BatchRunItem(line))
            .ToList();
    }

    private static string? GetOptionalString(JsonElement el, string prop)
    {
        return el.TryGetProperty(prop, out JsonElement val)
            ? val.GetString()
            : null;
    }

    private static int? GetOptionalInt(JsonElement el, string prop)
    {
        return el.TryGetProperty(prop, out JsonElement val)
            && val.TryGetInt32(out int num)
            ? num
            : null;
    }

    #endregion
}
