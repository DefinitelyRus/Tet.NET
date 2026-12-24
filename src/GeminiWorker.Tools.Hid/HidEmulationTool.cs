using System.Text.Json;
using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Helpers;
using GeminiWorker.Core.Models;
using GeminiWorker.Core.Processes;
using GeminiWorker.Tools.Hid.Abstractions;
using GeminiWorker.Tools.Hid.Models;

namespace GeminiWorker.Tools.Hid;

/// <summary>
/// Emulates keyboard, mouse, and window actions via AutoHotkey v2.
/// </summary>
public sealed class HidEmulationTool : IWorkerTool
{
    #region Fields

    private readonly IProcessRunner _processRunner;
    private readonly IAhkLocator _ahkLocator;
    private readonly JsonElement _parametersSchema;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="HidEmulationTool"/>.
    /// </summary>
    /// <param name="processRunner">Process execution abstraction.</param>
    /// <param name="ahkLocator">AutoHotkey v2 executable locator.</param>
    public HidEmulationTool(
        IProcessRunner processRunner,
        IAhkLocator ahkLocator
    )
    {
        _processRunner = processRunner;
        _ahkLocator = ahkLocator;
        _parametersSchema = BuildSchema();
    }

    #endregion

    #region Properties

    /// <inheritdoc />
    public string Name => "hid_autohotkey";

    /// <inheritdoc />
    public string Description =>
        "Performs HID keyboard, mouse, or window actions via AutoHotkey v2.";

    /// <inheritdoc />
    public bool RequiresSafetyCheck => true;

    /// <inheritdoc />
    public JsonElement ParametersSchema => _parametersSchema;

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public string DescribeAction(JsonElement arguments)
    {
        HidActionRequest request = ParseRequest(arguments);
        string script = AhkScriptBuilder.Build(request);
        return $"AutoHotkey v2 script:\n{script}";
    }

    /// <inheritdoc />
    public async Task<ToolExecutionResult> ExecuteAsync(
        JsonElement arguments,
        CancellationToken ct = default
    )
    {
        string? exePath = _ahkLocator.Locate();
        if (exePath is null)
        {
            ToolExecutionResult missingAhk = new(
                Success: false,
                Output: string.Empty,
                ErrorMessage: "AutoHotkey v2 executable was not found."
            );
            return missingAhk;
        }

        HidActionRequest request = ParseRequest(arguments);
        string script = AhkScriptBuilder.Build(request);
        string tempFile = Path.Combine(
            Path.GetTempPath(),
            $"gemini-worker-{Guid.NewGuid():N}.ahk"
        );

        try
        {
            await File.WriteAllTextAsync(tempFile, script, ct);
            ProcessRunRequest runRequest = new(
                FileName: exePath,
                Arguments: $"\"{tempFile}\"",
                TimeoutSeconds: request.TimeoutSeconds
            );
            ProcessRunResult result = await _processRunner.RunAsync(
                runRequest,
                ct
            );

            string output = result.Success
                ? "AutoHotkey script executed successfully."
                : $"AHK exit code {result.ExitCode}: {result.StandardError}";
            ToolExecutionResult toolResult = new(
                Success: result.Success,
                Output: output,
                ErrorMessage: result.Success ? null : output
            );
            return toolResult;
        }

        finally
        {
            TryDeleteTempFile(tempFile);
        }
    }

    #endregion

    #region Private Helpers

    private static JsonElement BuildSchema()
    {
        Dictionary<string, object> props = new()
        {
            ["action"] = JsonSchemaHelper.StringProp(
                "HID action type.",
                [
                    "SendKeys",
                    "TypeText",
                    "MouseClick",
                    "MouseMove",
                    "ActivateWindow",
                    "CustomScript"
                ]
            ),
            ["text"] = JsonSchemaHelper.StringProp(
                "Keys, literal text, window title, or AHK v2 script body."
            ),
            ["x"] = JsonSchemaHelper.IntProp("Optional X screen coordinate."),
            ["y"] = JsonSchemaHelper.IntProp("Optional Y screen coordinate."),
            ["button"] = JsonSchemaHelper.StringProp(
                "Mouse button (Left, Right, Middle)."
            ),
            ["timeoutSeconds"] = JsonSchemaHelper.IntProp(
                "Maximum execution duration in seconds."
            )
        };
        return JsonSchemaHelper.BuildObjectSchema(props, ["action"]);
    }

    private static HidActionRequest ParseRequest(JsonElement arguments)
    {
        string rawAction = JsonSchemaHelper.GetString(
            arguments,
            "action",
            "TypeText"
        );
        bool parsed = Enum.TryParse(
            rawAction,
            ignoreCase: true,
            out HidActionType action
        );
        if (!parsed) action = HidActionType.TypeText;

        string text = JsonSchemaHelper.GetString(
            arguments,
            "text",
            string.Empty
        );
        int? x = ReadOptionalInt(arguments, "x");
        int? y = ReadOptionalInt(arguments, "y");
        string button = JsonSchemaHelper.GetString(
            arguments,
            "button",
            "Left"
        );
        int timeout = JsonSchemaHelper.GetInt(arguments, "timeoutSeconds", 15);

        HidActionRequest request = new(
            Action: action,
            Text: text,
            X: x,
            Y: y,
            Button: button,
            TimeoutSeconds: timeout
        );
        return request;
    }

    private static int? ReadOptionalInt(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out JsonElement value)) return null;
        return value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out int parsed)
            ? parsed
            : null;
    }

    private static void TryDeleteTempFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }

        catch (Exception)
        {
        }
    }

    #endregion
}
