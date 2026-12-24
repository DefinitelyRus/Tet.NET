using System.Text;
using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.FileSystem;

/// <summary>
/// Lists files and subdirectories within a specified directory.
/// </summary>
public sealed class DirectoryListTool : IWorkerTool
{
    #region Fields

    private readonly string? _defaultDirectory;
    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="DirectoryListTool"/>.
    /// </summary>
    /// <param name="defaultDirectory">Fallback directory path.</param>
    public DirectoryListTool(string? defaultDirectory = null)
    {
        _defaultDirectory = defaultDirectory;
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "fs_list_directory";

    /// <inheritdoc />
    public string Description =>
        "Lists files and folders inside a directory with optional pattern.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        string path = ResolvePath(arguments);
        return $"List directory '{path}'";
    }

    /// <inheritdoc />
    public Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string path = ResolvePath(arguments);
        if (!Directory.Exists(path))
        {
            ToolExecutionResult missingResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Directory not found: '{path}'."
            );
            return Task.FromResult(missingResult);
        }

        string pattern = JsonSchemaHelper.GetString(arguments, "pattern", "*");
        bool recursive = JsonSchemaHelper.GetBool(
            arguments,
            "recursive",
            false
        );
        int maxEntries = JsonSchemaHelper.GetInt(arguments, "maxEntries", 200);
        if (maxEntries <= 0) maxEntries = 200;

        SearchOption option = recursive
            ? SearchOption.AllDirectories
            : SearchOption.TopDirectoryOnly;

        try
        {
            IEnumerable<string> entries = Directory.EnumerateFileSystemEntries(
                path,
                pattern,
                option
            );
            string output = FormatEntries(path, entries, maxEntries, ct);
            ToolExecutionResult okResult = new(
                Success: true,
                Output: output
            );
            return Task.FromResult(okResult);
        }

        catch (Exception ex)
        {
            ToolExecutionResult errorResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Failed to list directory: {ex.Message}"
            );
            return Task.FromResult(errorResult);
        }
    }

    #endregion

    #region Private Helpers

    private static JsonElement BuildSchema()
    {
        Dictionary<string, object> props = new()
        {
            ["path"] = JsonSchemaHelper.StringProp(
                "Directory path to inspect."
            ),
            ["pattern"] = JsonSchemaHelper.StringProp(
                "Optional glob search pattern (default '*')."
            ),
            ["recursive"] = JsonSchemaHelper.BoolProp(
                "True to include subdirectories."
            ),
            ["maxEntries"] = JsonSchemaHelper.IntProp(
                "Maximum number of entries to return."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props);
    }

    private string ResolvePath(JsonElement arguments)
    {
        string fallback = _defaultDirectory ?? Directory.GetCurrentDirectory();
        return JsonSchemaHelper.GetString(arguments, "path", fallback);
    }

    private static string FormatEntries(
        string root,
        IEnumerable<string> entries,
        int maxEntries,
        CancellationToken ct
    )
    {
        StringBuilder builder = new();
        int count = 0;

        foreach (string entry in entries)
        {
            ct.ThrowIfCancellationRequested();
            string relative = Path.GetRelativePath(root, entry);
            string marker = Directory.Exists(entry) ? "[DIR]  " : "[FILE] ";
            builder.AppendLine($"{marker}{relative}");
            count++;

            if (count >= maxEntries)
            {
                builder.AppendLine("... [truncated]");
                break;
            }
        }

        return count == 0 ? "(empty directory)" : builder.ToString().TrimEnd();
    }

    #endregion
}
