using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.Git;

/// <summary>
/// Creates a git commit with a specified message.
/// </summary>
public sealed class GitCommitTool : IWorkerTool
{
    private readonly string _defaultWorkingDirectory;

    /// <summary>
    /// Initializes a new instance of <see cref="GitCommitTool"/>.
    /// </summary>
    /// <param name="defaultWorkingDirectory">
    /// Default repository directory.
    /// </param>
    public GitCommitTool(string defaultWorkingDirectory)
    {
        _defaultWorkingDirectory = defaultWorkingDirectory;
    }

    /// <inheritdoc />
    public string Name => "git_commit";

    /// <inheritdoc />
    public string Description =>
        "Commit staged changes (or all tracked changes when stageAll=true).";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => true;

    /// <inheritdoc />
    public JsonElement ParametersSchema { get; } =
        JsonSchemaHelper.BuildObjectSchema(
            new Dictionary<string, object>
            {
                ["message"] = JsonSchemaHelper.StringProp(
                    "Commit message."
                ),
                ["stageAll"] = new Dictionary<string, object>
                {
                    ["type"] = "boolean",
                    ["description"] = "True to pass -a to git commit."
                },
                ["workingDirectory"] = JsonSchemaHelper.StringProp(
                    "Optional repository path."
                )
            },
            ["message"]
        );

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        string msg = JsonSchemaHelper.GetString(
            arguments,
            "message",
            string.Empty
        );
        return $"git commit: {msg}";
    }

    /// <inheritdoc />
    public Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string message = JsonSchemaHelper.GetString(
            arguments,
            "message",
            string.Empty
        );
        if (string.IsNullOrWhiteSpace(message))
        {
            return Task.FromResult(
                new ToolExecutionResult(
                    false,
                    string.Empty,
                    ErrorMessage: "Missing message."
                )
            );
        }

        bool stageAll = arguments.TryGetProperty("stageAll", out JsonElement s)
            && s.ValueKind == JsonValueKind.True;
        string? dir = JsonSchemaHelper.GetString(
            arguments,
            "workingDirectory"
        );
        string escaped = message.Replace("\"", "\\\"");
        string args = stageAll
            ? $"commit -a -m \"{escaped}\""
            : $"commit -m \"{escaped}\"";
        return GitCommandRunner.RunAsync(
            args,
            dir ?? _defaultWorkingDirectory,
            ct
        );
    }
}
