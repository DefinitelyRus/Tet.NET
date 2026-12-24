namespace GeminiWorker.Tools.Hid.Models;

/// <summary>
/// Parsed request describing an AutoHotkey v2 HID action.
/// </summary>
/// <param name="Action">Action type to perform.</param>
/// <param name="Text">Keys, literal text, window title, or script.</param>
/// <param name="X">Optional X coordinate.</param>
/// <param name="Y">Optional Y coordinate.</param>
/// <param name="Button">Mouse button name for clicks.</param>
/// <param name="TimeoutSeconds">Timeout in seconds for execution.</param>
public sealed record HidActionRequest(
    HidActionType Action,
    string Text,
    int? X = null,
    int? Y = null,
    string Button = "Left",
    int TimeoutSeconds = 15
);
