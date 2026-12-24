using GeminiWorker.Agent.Abstractions;
using GeminiWorker.Cli.Parsing;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Cli.Modes;

/// <summary>
/// Interactive REPL loop for testing models, personalities, and tools.
/// </summary>
public sealed class ReplRunner
{
    #region Fields

    private readonly IWorkerAgent _agent;
    private readonly IReadOnlyList<IWorkerTool> _tools;
    private readonly WorkerConfig _config;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="ReplRunner"/>.
    /// </summary>
    /// <param name="agent">Worker agent instance.</param>
    /// <param name="tools">Registered tools list.</param>
    /// <param name="config">Loaded worker configuration.</param>
    public ReplRunner(
        IWorkerAgent agent,
        IReadOnlyList<IWorkerTool> tools,
        WorkerConfig config
    )
    {
        _agent = agent;
        _tools = tools;
        _config = config;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Starts the interactive command loop until /exit or EOF.
    /// </summary>
    /// <param name="options">Initial CLI options.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Process exit code.</returns>
    public async Task<int> RunAsync(
        CliOptions options,
        CancellationToken ct = default
    )
    {
        string model = options.Model ?? _config.DefaultModel;
        string personality = options.Personality ?? _config.DefaultPersonality;
        SafetyMode mode = options.SafetyMode;

        Console.WriteLine(
            $"gemini-worker-agent REPL | model={model} | " +
            $"personality={personality} | mode={mode}"
        );
        Console.WriteLine("Type /help for commands or /exit to quit.");

        while (!ct.IsCancellationRequested)
        {
            Console.Write("> ");
            string? input = Console.ReadLine();
            if (input is null) break;

            string trimmed = input.Trim();
            if (trimmed.Length == 0) continue;

            if (trimmed.StartsWith("/", StringComparison.Ordinal))
            {
                bool shouldExit = HandleCommand(
                    trimmed,
                    ref model,
                    ref personality,
                    ref mode
                );
                if (shouldExit) break;
                continue;
            }

            AgentRunRequest request = new(
                Prompt: trimmed,
                Model: model,
                Personality: personality,
                SafetyMode: mode,
                WorkingDirectory: options.WorkingDirectory,
                ApiKeyId: options.ApiKeyId
            );
            AgentRunResult result = await _agent.RunAsync(request, ct);
            if (result.Success)
            {
                Console.WriteLine(result.FinalText);
            }
            else
            {
                Console.Error.WriteLine(result.ErrorMessage ?? "Run failed.");
            }
        }

        return 0;
    }

    #endregion

    #region Private Helpers

    private bool HandleCommand(
        string line,
        ref string model,
        ref string personality,
        ref SafetyMode mode
    )
    {
        string[] parts = line.Split(' ', 2, StringSplitOptions.TrimEntries);
        string cmd = parts[0].ToLowerInvariant();
        string arg = parts.Length > 1 ? parts[1] : string.Empty;

        switch (cmd)
        {
            case "/exit":
            case "/quit":
                return true;

            case "/help":
                PrintHelp();
                break;

            case "/tools":
                foreach (IWorkerTool tool in _tools)
                {
                    Console.WriteLine($"- {tool.Name}: {tool.Description}");
                }
                break;

            case "/model":
                if (arg.Length > 0) model = arg;
                Console.WriteLine($"Active model: {model}");
                break;

            case "/personality":
                if (arg.Length > 0) personality = arg;
                Console.WriteLine($"Active personality: {personality}");
                break;

            case "/mode":
                mode = ParseMode(arg, mode);
                Console.WriteLine($"Active safety mode: {mode}");
                break;

            default:
                Console.WriteLine($"Unknown command '{cmd}'. Type /help.");
                break;
        }

        return false;
    }

    private static SafetyMode ParseMode(string value, SafetyMode current)
    {
        return value.ToLowerInvariant() switch
        {
            "standard" => SafetyMode.Standard,
            "auto" => SafetyMode.AutoApprove,
            "auto-approve" => SafetyMode.AutoApprove,
            "dry-run" => SafetyMode.DryRun,
            "dryrun" => SafetyMode.DryRun,
            "unrestricted" => SafetyMode.Unrestricted,
            _ => current
        };
    }

    private static void PrintHelp()
    {
        Console.WriteLine("/help               Show REPL commands");
        Console.WriteLine("/model <name>       Switch Gemini model");
        Console.WriteLine("/personality <name> Switch personality preset");
        Console.WriteLine("/mode <mode>        standard|auto|dry-run|unrestricted");
        Console.WriteLine("/tools              List registered tools");
        Console.WriteLine("/exit               Exit the REPL");
    }

    #endregion
}
