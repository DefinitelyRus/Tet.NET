using TetNet.Cli.Composition;
using TetNet.Cli.Modes;
using TetNet.Cli.Parsing;
using TetNet.Core.Abstractions;
using TetNet.Core.Logging;
using TetNet.Core.Models;

namespace TetNet.Cli;

/// <summary>
/// Application entry point for the gemini-worker-agent CLI and MCP server.
/// </summary>
public static class Program
{
    #region Entry Point

    /// <summary>
    /// Parses CLI options and routes execution to the requested mode.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Process exit code.</returns>
    public static async Task<int> Main(string[] args)
    {
        CliOptions options = CliArgumentsParser.Parse(args);
        if (options.ErrorMessage is not null)
        {
            Console.Error.WriteLine($"Error: {options.ErrorMessage}");
            PrintUsage();
            return 1;
        }

        if (options.ShowHelp)
        {
            PrintUsage();
            return 0;
        }

        if (options.McpMode || options.JsonOutput)
        {
            Log.SetWriter(Console.Error);
        }

        WorkerServiceFactory factory = WorkerServiceFactory.Create(options);
        if (TryHandleListing(options, factory))
        {
            return 0;
        }

        using CancellationTokenSource cts = new();
        Console.CancelKeyPress += (sender, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cts.Cancel();
        };

        if (options.McpMode)
        {
            McpServerRunner mcp = new(
                factory.Agent,
                factory.Tools,
                factory.SafetyPolicy,
                options.SafetyMode,
                Console.In,
                Console.Out
            );
            return await mcp.RunAsync(cts.Token);
        }

        if (options.ReplMode)
        {
            ReplRunner repl = new(
                factory.Agent,
                factory.Tools,
                factory.Config
            );
            return await repl.RunAsync(options, cts.Token);
        }

        if (!string.IsNullOrWhiteSpace(options.BatchPath))
        {
            BatchRunner batch = new(factory.Agent);
            return await batch.RunAsync(options, cts.Token);
        }

        SingleShotRunner singleShot = new(factory.Agent);
        return await singleShot.RunAsync(options, cts.Token);
    }

    #endregion

    #region Private Helpers

    private static bool TryHandleListing(
        CliOptions options,
        WorkerServiceFactory factory
    )
    {
        if (options.ListTools)
        {
            foreach (IWorkerTool tool in factory.Tools)
            {
                string flag = tool.RequiresSafetyCheck ? "checked" : "read";
                Console.WriteLine($"{tool.Name} [{flag}]: {tool.Description}");
            }
            return true;
        }

        if (options.ListPersonalities)
        {
            IReadOnlyList<string> names = factory.PersonalityLoader.ListNames();
            foreach (string name in names)
            {
                Console.WriteLine(name);
            }
            return true;
        }

        if (options.ListModels)
        {
            foreach (string model in factory.Config.KnownModels)
            {
                Console.WriteLine(model);
            }
            return true;
        }

        if (options.ListKeys)
        {
            ApiKeysStore store = factory.KeyStoreLoader.Load(
                factory.Config.ApiKeysPath
            );
            foreach (ApiKeyEntry entry in store.Entries)
            {
                string defMark = entry.IsDefault ? " [default]" : string.Empty;
                Console.WriteLine(
                    $"{entry.Id} ({entry.Platform}){defMark}: " +
                    $"{entry.Name} - {entry.Description}"
                );
            }
            return true;
        }

        return false;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: gemini-worker-agent [prompt] [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  -m, --model <name>        Gemini model override");
        Console.WriteLine("  -p, --personality <name>  Personality preset name");
        Console.WriteLine("  --config <path>           Path to config JSON");
        Console.WriteLine("  --env-file <path>         Path to .env file");
        Console.WriteLine("  --profile <name>          Agent profile (budgie, parrot, maya)");
        Console.WriteLine("  --await-rate-limit        Wait for day-long rate limits to lift");
        Console.WriteLine("  --api-key <id>            API key entry ID");
        Console.WriteLine("  --working-dir <path>      Default working directory");
        Console.WriteLine("  --json                    Emit JSON output");
        Console.WriteLine("  --repl                    Start interactive REPL");
        Console.WriteLine("  --mcp                     Run stdio MCP server");
        Console.WriteLine("  --auto-approve            Skip prompts if unblocked");
        Console.WriteLine("  --dry-run                 Preview checked actions");
        Console.WriteLine("  --unrestricted            Bypass safety checks");
        Console.WriteLine("  --list-tools              List registered tools");
        Console.WriteLine("  --list-personalities      List personality presets");
        Console.WriteLine("  --list-models             List known Gemini models");
        Console.WriteLine("  --list-keys               List stored API keys");
        Console.WriteLine("  -h, --help                Show this help text");
    }

    #endregion
}
