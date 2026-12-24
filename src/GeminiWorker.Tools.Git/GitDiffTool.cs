using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.Git;

/// <summary>
/// Shows unstaged or staged git diff for a repository.
/// </summary>
public sealed class GitDiffTool : IWorkerTool
{
    private readonly string _defaultWorkingDirectory;

    /// <summary>
    /// Initializes a new instance of <see cref="GitDiffTool"/>.
    /// </summary>
    /// <param name="defaultWorkingDirectory">
    /// Default repository directory.
    /// </param>
    public GitDiffTool(string defaultWorkingDirectory)
    {
        _defaultWorkingDirectory = defaultWorkingDirectory;
    }

    /// <inheritdoc />
    public string Name => "git_diff";

    /// <inheritdoc />
    public string Description =>
        "Show git diff (unstaged by default, or staged when staged=true).";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema { get; } =
        JsonSchemaHelper.BuildObjectSchema(
            new Dictionary<string, object>
            {
                ["staged"] = new Dictionary<string, object>
                {
                    ["type"] = "boolean",
                    ["description"] = "True to diff staged changes."
                },
                ["workingDirectory"] = JsonSchemaHelper.StringProp(
                    "Optional repository path."
                )
            }
        );

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments) =>
        "Inspect git diff";

    /// <inheritdoc />
    public Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        bool staged = arguments.TryGetProperty("staged", out JsonElement s)
            && s.ValueKind == JsonValueKind.True;
        string? dir = JsonSchemaHelper.GetString(
            arguments,
            "workingDirectory"
        );
        string args = staged ? "diff --staged" : "diff";
        return GitCommandRunner.RunAsync(
            args,
            dir ?? _defaultWorkingDirectory,
            ct
        );
    }
}
