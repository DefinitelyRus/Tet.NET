using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.FileSystem;

/// <summary>
/// Searches text files within a directory by literal or regex query.
/// </summary>
public sealed class FileSearchTool : IWorkerTool
{
    #region Fields

    private readonly string? _defaultDirectory;
    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="FileSearchTool"/>.
    /// </summary>
    /// <param name="defaultDirectory">Fallback root directory.</param>
    public FileSearchTool(string? defaultDirectory = null)
    {
        _defaultDirectory = defaultDirectory;
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "fs_search_text";

    /// <inheritdoc />
    public string Description =>
        "Searches files under a directory for literal or regex matches.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        string query = JsonSchemaHelper.GetString(
            arguments,
            "query",
            string.Empty
        );
        string path = ResolvePath(arguments);
        return $"Search '{query}' in '{path}'";
    }

    /// <inheritdoc />
    public async Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string query = JsonSchemaHelper.GetString(
            arguments,
            "query",
            string.Empty
        );
        if (string.IsNullOrWhiteSpace(query))
        {
            ToolExecutionResult emptyResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: "Missing required 'query' argument."
            );
            return emptyResult;
        }

        string root = ResolvePath(arguments);
        if (!Directory.Exists(root))
        {
            ToolExecutionResult missingResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Directory not found: '{root}'."
            );
            return missingResult;
        }

        string pattern = JsonSchemaHelper.GetString(arguments, "pattern", "*");
        bool isRegex = JsonSchemaHelper.GetBool(arguments, "isRegex", false);
        int maxMatches = JsonSchemaHelper.GetInt(arguments, "maxMatches", 100);
        if (maxMatches <= 0) maxMatches = 100;

        try
        {
            string output = await SearchFilesAsync(
                root,
                query,
                pattern,
                isRegex,
                maxMatches,
                ct
            );
            ToolExecutionResult okResult = new(
                Success: true,
                Output: output
            );
            return okResult;
        }

        catch (Exception ex)
        {
            ToolExecutionResult errorResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Search failed: {ex.Message}"
            );
            return errorResult;
        }
    }

    #endregion

    #region Private Helpers

    private static JsonElement BuildSchema()
    {
        Dictionary<string, object> props = new()
        {
            ["query"] = JsonSchemaHelper.StringProp(
                "Literal text or regular expression to match."
            ),
            ["path"] = JsonSchemaHelper.StringProp(
                "Root directory path to search."
            ),
            ["pattern"] = JsonSchemaHelper.StringProp(
                "File glob filter such as '*.cs'."
            ),
            ["isRegex"] = JsonSchemaHelper.BoolProp(
                "True to treat query as a regular expression."
            ),
            ["maxMatches"] = JsonSchemaHelper.IntProp(
                "Maximum number of matching lines to return."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["query"]);
    }

    private string ResolvePath(JsonElement arguments)
    {
        string fallback = _defaultDirectory ?? Directory.GetCurrentDirectory();
        return JsonSchemaHelper.GetString(arguments, "path", fallback);
    }

    private static async Task<string> SearchFilesAsync(
        string root,
        string query,
        string pattern,
        bool isRegex,
        int maxMatches,
        CancellationToken ct
    )
    {
        Regex? regex = isRegex
            ? new Regex(
                query,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            )
            : null;
        StringBuilder builder = new();
        int totalMatches = 0;

        IEnumerable<string> files = Directory.EnumerateFiles(
            root,
            pattern,
            SearchOption.AllDirectories
        );

        foreach (string file in files)
        {
            ct.ThrowIfCancellationRequested();
            if (IsIgnoredPath(file)) continue;

            string[] lines = await ReadLinesSafeAsync(file, ct);
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                bool matched = regex is not null
                    ? regex.IsMatch(line)
                    : line.Contains(query, StringComparison.OrdinalIgnoreCase);

                if (!matched) continue;

                string rel = Path.GetRelativePath(root, file);
                builder.AppendLine($"{rel}:{index + 1}: {line.Trim()}");
                totalMatches++;

                if (totalMatches >= maxMatches)
                {
                    builder.AppendLine("... [truncated]");
                    return builder.ToString().TrimEnd();
                }
            }
        }

        return totalMatches == 0
            ? "No matches found."
            : builder.ToString().TrimEnd();
    }

    private static bool IsIgnoredPath(string path)
    {
        string normalized = path.Replace('\\', '/');
        return normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains(
                "/.git/",
                StringComparison.OrdinalIgnoreCase
            );
    }

    private static async Task<string[]> ReadLinesSafeAsync(
        string file,
        CancellationToken ct
    )
    {
        try
        {
            return await File.ReadAllLinesAsync(file, ct);
        }

        catch (Exception)
        {
            return [];
        }
    }

    #endregion
}
