using System.Text;
using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Tools.FileSystem;

/// <summary>
/// Writes or appends UTF-8 text content to a local file.
/// </summary>
public sealed class FileWriteTool : IWorkerTool
{
    #region Fields

    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="FileWriteTool"/>.
    /// </summary>
    public FileWriteTool()
    {
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "fs_write_file";

    /// <inheritdoc />
    public string Description =>
        "Writes or appends UTF-8 text content to a file path.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => true;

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
        bool append = JsonSchemaHelper.GetBool(arguments, "append", false);
        string verb = append ? "Append to" : "Write";
        return $"{verb} file '{path}'";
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

        string content = JsonSchemaHelper.GetString(
            arguments,
            "content",
            string.Empty
        );
        bool append = JsonSchemaHelper.GetBool(arguments, "append", false);

        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (append)
            {
                await File.AppendAllTextAsync(path, content, Encoding.UTF8, ct);
            }
            else
            {
                await File.WriteAllTextAsync(path, content, Encoding.UTF8, ct);
            }

            string verb = append ? "Appended to" : "Wrote";
            string message = $"{verb} '{path}' ({content.Length} chars).";
            ToolExecutionResult okResult = new(
                Success: true,
                Output: message
            );
            return okResult;
        }

        catch (Exception ex)
        {
            ToolExecutionResult errorResult = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: $"Failed to write file: {ex.Message}"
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
            ["path"] = JsonSchemaHelper.StringProp("Target file path."),
            ["content"] = JsonSchemaHelper.StringProp("UTF-8 content text."),
            ["append"] = JsonSchemaHelper.BoolProp(
                "True to append instead of overwriting."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["path", "content"]);
    }

    #endregion
}
