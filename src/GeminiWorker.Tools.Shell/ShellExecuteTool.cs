using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Processes;

namespace GeminiWorker.Tools.Shell;

/// <summary>
/// Executes command-line commands via pwsh, cmd, or sh.
/// </summary>
public sealed class ShellExecuteTool : IWorkerTool
{
    #region Fields

    private readonly IProcessRunner _processRunner;
    private readonly int _defaultTimeoutSeconds;
    private readonly string? _defaultWorkingDirectory;
    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="ShellExecuteTool"/>.
    /// </summary>
    /// <param name="processRunner">Process execution abstraction.</param>
    /// <param name="defaultTimeoutSeconds">Default timeout seconds.</param>
    /// <param name="defaultWorkingDirectory">Default working dir.</param>
    public ShellExecuteTool(
        IProcessRunner processRunner,
        int defaultTimeoutSeconds = 30,
        string? defaultWorkingDirectory = null
    )
    {
        _processRunner = processRunner;
        _defaultTimeoutSeconds = defaultTimeoutSeconds;
        _defaultWorkingDirectory = defaultWorkingDirectory;
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "shell_execute";

    /// <inheritdoc />
    public string Description =>
        "Runs a command using pwsh, cmd, or sh and returns stdout/stderr.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => true;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        ShellExecuteRequest request = ParseRequest(arguments);
        return request.Command;
    }

    /// <inheritdoc />
    public async Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        ShellExecuteRequest request = ParseRequest(arguments);
        if (string.IsNullOrWhiteSpace(request.Command))
        {
            ToolExecutionResult emptyResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: "Missing required 'command' argument."
            );
            return emptyResult;
        }

        (string fileName, string argsText) = BuildInvocation(request);
        ProcessRunRequest runRequest = new(
            FileName: fileName,
            Arguments: argsText,
            WorkingDirectory: request.WorkingDirectory,
            TimeoutSeconds: request.TimeoutSeconds
        );
        ProcessRunResult runResult = await _processRunner.RunAsync(
            runRequest,
            ct
        );

        string formatted = FormatOutput(runResult);
        ToolExecutionResult toolResult = new(
            Success: runResult.Success,
            Output: formatted,
            ErrorMessage: runResult.Success ? null : formatted
        );
        return toolResult;
    }

    #endregion

    #region Private Helpers

    private static JsonElement BuildSchema()
    {
        Dictionary<string, object> props = new()
        {
            ["command"] = JsonSchemaHelper.StringProp(
                "Shell command string to execute."
            ),
            ["shell"] = JsonSchemaHelper.StringProp(
                "Shell interpreter to use.",
                ["pwsh", "cmd", "sh"]
            ),
            ["workingDirectory"] = JsonSchemaHelper.StringProp(
                "Optional working directory for command execution."
            ),
            ["timeoutSeconds"] = JsonSchemaHelper.IntProp(
                "Maximum execution duration in seconds."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["command"]);
    }

    private ShellExecuteRequest ParseRequest(JsonElement arguments)
    {
        string defaultShell = RuntimeInformation.IsOSPlatform(
            OSPlatform.Windows
        )
            ? "pwsh"
            : "sh";
        string command = JsonSchemaHelper.GetString(
            arguments,
            "command",
            string.Empty
        );
        string shell = JsonSchemaHelper.GetString(
            arguments,
            "shell",
            defaultShell
        );
        string? workDir = JsonSchemaHelper.GetString(
            arguments,
            "workingDirectory"
        ) ?? _defaultWorkingDirectory;
        int timeout = JsonSchemaHelper.GetInt(
            arguments,
            "timeoutSeconds",
            _defaultTimeoutSeconds
        );

        ShellExecuteRequest request = new(
            Command: command,
            Shell: shell,
            WorkingDirectory: workDir,
            TimeoutSeconds: timeout
        );
        return request;
    }

    private static (string FileName, string Arguments) BuildInvocation(
        ShellExecuteRequest request
    )
    {
        string escaped = request.Command.Replace("\"", "\\\"");
        string normalized = request.Shell.ToLowerInvariant();
        return normalized switch
        {
            "cmd" => ("cmd.exe", $"/c {request.Command}"),
            "sh" => ("/bin/sh", $"-c \"{escaped}\""),
            _ => (
                "pwsh",
                $"-NoProfile -NonInteractive -Command \"{escaped}\""
            )
        };
    }

    private static string FormatOutput(ProcessRunResult result)
    {
        StringBuilder builder = new();
        builder.AppendLine($"ExitCode: {result.ExitCode}");

        if (!string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            builder.AppendLine("STDOUT:");
            builder.AppendLine(result.StandardOutput.TrimEnd());
        }

        if (!string.IsNullOrWhiteSpace(result.StandardError))
        {
            builder.AppendLine("STDERR:");
            builder.AppendLine(result.StandardError.TrimEnd());
        }

        return builder.ToString().TrimEnd();
    }

    #endregion
}
