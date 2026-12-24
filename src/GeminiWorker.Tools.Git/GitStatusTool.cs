using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.Git;

/// <summary>
/// Returns short git status and current branch for a repository.
/// </summary>
public sealed class GitStatusTool : IWorkerTool
{
    private readonly string _defaultWorkingDirectory;

    /// <summary>
    /// Initializes a new instance of <see cref="GitStatusTool"/>.
    /// </summary>
    /// <param name="defaultWorkingDirectory">
    /// Default repository directory.
    /// </param>
    public GitStatusTool(string defaultWorkingDirectory)
    {
        _defaultWorkingDirectory = defaultWorkingDirectory;
    }

    /// <inheritdoc />
    public string Name => "git_status";

    /// <inheritdoc />
    public string Description =>
        "Show git branch and short working tree status.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema { get; } =
        JsonSchemaHelper.BuildObjectSchema(
            new Dictionary<string, object>
            {
                ["workingDirectory"] = JsonSchemaHelper.StringProp(
                    "Optional repository path."
                )
            }
        );

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments) =>
        "Check git status";

    /// <inheritdoc />
    public Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string? dir = JsonSchemaHelper.GetString(
            arguments,
            "workingDirectory"
        );
        return GitCommandRunner.RunAsync(
            "status --short --branch",
            dir ?? _defaultWorkingDirectory,
            ct
        );
    }
}
