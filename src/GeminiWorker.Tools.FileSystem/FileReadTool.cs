using System.Text;
using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.FileSystem;

/// <summary>
/// Reads text content or a line range from a local file.
/// </summary>
public sealed class FileReadTool : IWorkerTool
{
    #region Constants

    private const int DefaultMaxChars = 32000;

    #endregion

    #region Fields

    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="FileReadTool"/>.
    /// </summary>
    public FileReadTool()
    {
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "fs_read_file";

    /// <inheritdoc />
    public string Description =>
        "Reads text content or a specific line range from a file.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => false;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        string path = JsonSchemaHelper.GetString(
            arguments,
            "path",
            string.Empty
        );
        return $"Read file '{path}'";
    }

    /// <inheritdoc />
    public async Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string path = JsonSchemaHelper.GetString(
            arguments,
            "path",
            string.Empty
        );
        if (string.IsNullOrWhiteSpace(path))
        {
            ToolExecutionResult emptyResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: "Missing required 'path' argument."
            );
            return emptyResult;
        }

        if (!File.Exists(path))
        {
            ToolExecutionResult missingResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"File not found: '{path}'."
            );
            return missingResult;
        }

        int startLine = JsonSchemaHelper.GetInt(arguments, "startLine", 1);
        int endLine = JsonSchemaHelper.GetInt(arguments, "endLine", 0);
        if (startLine < 1) startLine = 1;

        try
        {
            string[] lines = await File.ReadAllLinesAsync(path, ct);
            string output = SliceLines(lines, startLine, endLine);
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
                ErrorMessage: $"Failed to read file: {ex.Message}"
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
            ["path"] = JsonSchemaHelper.StringProp("File path to read."),
            ["startLine"] = JsonSchemaHelper.IntProp(
                "1-based inclusive starting line number."
            ),
            ["endLine"] = JsonSchemaHelper.IntProp(
                "1-based inclusive ending line number (0 for EOF)."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["path"]);
    }

    private static string SliceLines(
        string[] lines,
        int startLine,
        int endLine
    )
    {
        int effectiveEnd = endLine > 0 && endLine < lines.Length
            ? endLine
            : lines.Length;
        StringBuilder builder = new();

        for (int index = startLine - 1; index < effectiveEnd; index++)
        {
            if (index >= lines.Length) break;
            builder.AppendLine($"{index + 1}: {lines[index]}");
            if (builder.Length >= DefaultMaxChars)
            {
                builder.AppendLine("... [truncated]");
                break;
            }
        }

        return builder.ToString().TrimEnd();
    }

    #endregion
}
