using System.Text.Json;
using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Cli.Parsing;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Cli.Modes;

/// <summary>
/// Executes a single prompt from CLI arguments or piped stdin.
/// </summary>
public sealed class SingleShotRunner
{
    #region Constants

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    #endregion

    #region Fields

    private readonly IWorkerAgent _agent;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="SingleShotRunner"/>.
    /// </summary>
    /// <param name="agent">Configured worker agent instance.</param>
    public SingleShotRunner(IWorkerAgent agent)
    {
        _agent = agent;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Runs the single-shot prompt and writes plain or JSON output.
    /// </summary>
    /// <param name="options">Parsed command-line options.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Process exit code (0 on success, 1 on failure).</returns>
    public async Task<int> RunAsync(
        CliOptions options,
        CancellationToken ct = default
    )
    {
        string prompt = await ResolvePromptAsync(options.Prompt, ct);
        if (string.IsNullOrWhiteSpace(prompt))
        {
            Console.Error.WriteLine("Error: Provide a prompt or pipe stdin.");
            return 1;
        }

        AgentRunRequest request = new(
            Prompt: prompt,
            Model: options.Model,
            Personality: options.Personality,
            SafetyMode: options.SafetyMode,
            WorkingDirectory: options.WorkingDirectory,
            ApiKeyId: options.ApiKeyId
        );

        AgentRunResult result = await _agent.RunAsync(request, ct);
        if (options.JsonOutput)
        {
            string json = JsonSerializer.Serialize(result, JsonOptions);
            Console.WriteLine(json);
            return result.Success ? 0 : 1;
        }

        if (result.Success)
        {
            Console.WriteLine(result.FinalText);
            return 0;
        }

        Console.Error.WriteLine(result.ErrorMessage ?? "Agent run failed.");
        return 1;
    }

    #endregion

    #region Private Helpers

    private static async Task<string> ResolvePromptAsync(
        string? argPrompt,
        CancellationToken ct
    )
    {
        string? piped = Console.IsInputRedirected
            ? await Console.In.ReadToEndAsync(ct)
            : null;
        string trimmedArg = argPrompt?.Trim() ?? string.Empty;
        string trimmedPiped = piped?.Trim() ?? string.Empty;

        if (trimmedArg.Length > 0 && trimmedPiped.Length > 0)
        {
            return $"{trimmedArg}\n\n{trimmedPiped}";
        }

        return trimmedArg.Length > 0 ? trimmedArg : trimmedPiped;
    }

    #endregion
}
