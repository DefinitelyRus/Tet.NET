using TetNet.Core.Models;

namespace TetNet.Cli.Parsing;

/// <summary>
/// Parses raw command-line arguments into <see cref="CliOptions"/>.
/// </summary>
public static class CliArgumentsParser
{
    #region Public Methods

    /// <summary>
    /// Parses the supplied argument array into structured options.
    /// </summary>
    /// <param name="args">Raw CLI arguments passed to Main.</param>
    /// <returns>Populated <see cref="CliOptions"/> instance.</returns>
    public static CliOptions Parse(string[] args)
    {
        CliOptions options = new();
        List<string> promptParts = new();

        for (int index = 0; index < args.Length; index++)
        {
            string arg = args[index];
            switch (arg)
            {
                case "--help":
                case "-h":
                    options.ShowHelp = true;
                    break;

                case "--json":
                    options.JsonOutput = true;
                    break;

                case "--repl":
                    options.ReplMode = true;
                    break;

                case "--mcp":
                    options.McpMode = true;
                    break;

                case "--auto-approve":
                    options.SafetyMode = SafetyMode.AutoApprove;
                    break;

                case "--dry-run":
                    options.SafetyMode = SafetyMode.DryRun;
                    break;

                case "--unrestricted":
                    options.SafetyMode = SafetyMode.Unrestricted;
                    break;

                case "--list-tools":
                    options.ListTools = true;
                    break;

                case "--list-personalities":
                    options.ListPersonalities = true;
                    break;

                case "--list-models":
                    options.ListModels = true;
                    break;

                case "--list-keys":
                    options.ListKeys = true;
                    break;

                case "--model":
                case "-m":
                    if (!TryReadValue(args, ref index, arg, out string? model))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.Model = model;
                    break;

                case "--personality":
                case "-p":
                    if (!TryReadValue(args, ref index, arg, out string? pers))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.Personality = pers;
                    break;

                case "--config":
                    if (!TryReadValue(args, ref index, arg, out string? cfg))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.ConfigPath = cfg;
                    break;

                case "--env-file":
                    if (!TryReadValue(args, ref index, arg, out string? kp))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.ApiKeysPath = kp;
                    break;

                case "--profile":
                    if (!TryReadValue(args, ref index, arg, out string? prof))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.Profile = prof;
                    break;

                case "--await-rate-limit":
                    options.AwaitRateLimit = true;
                    break;

                case "--api-key":
                    if (!TryReadValue(args, ref index, arg, out string? kid))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.ApiKeyId = kid;
                    break;

                case "--working-dir":
                    if (!TryReadValue(args, ref index, arg, out string? dir))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.WorkingDirectory = dir;
                    break;

                case "--batch":
                    if (!TryReadValue(args, ref index, arg, out string? bp))
                    {
                        options.ErrorMessage = $"Missing value for {arg}.";
                        return options;
                    }
                    options.BatchPath = bp;
                    break;

                case "--max-concurrency":
                    if (!TryReadValue(args, ref index, arg, out string? concRaw)
                        || !int.TryParse(concRaw, out int conc)
                        || conc < 1)
                    {
                        options.ErrorMessage =
                            $"Invalid integer >= 1 for {arg}.";
                        return options;
                    }
                    options.MaxConcurrency = conc;
                    break;

                case "--timeout":
                    if (!TryReadValue(args, ref index, arg, out string? toRaw)
                        || !int.TryParse(toRaw, out int timeoutSec)
                        || timeoutSec < 1)
                    {
                        options.ErrorMessage =
                            $"Invalid integer >= 1 for {arg}.";
                        return options;
                    }
                    options.TimeoutSeconds = timeoutSec;
                    break;

                default:
                    if (arg.StartsWith("-", StringComparison.Ordinal))
                    {
                        options.ErrorMessage = $"Unknown flag '{arg}'.";
                        return options;
                    }
                    promptParts.Add(arg);
                    break;
            }
        }

        if (promptParts.Count > 0)
        {
            options.Prompt = string.Join(" ", promptParts);
        }

        return options;
    }

    #endregion

    #region Private Helpers

    private static bool TryReadValue(
        string[] args,
        ref int index,
        string flag,
        out string? value
    )
    {
        if (index + 1 >= args.Length)
        {
            value = null;
            return false;
        }

        index++;
        value = args[index];
        return !string.IsNullOrWhiteSpace(value) || flag == "--working-dir";
    }

    #endregion
}
