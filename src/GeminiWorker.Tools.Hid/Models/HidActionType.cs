namespace GeminiWorker.Tools.Hid.Models;

/// <summary>
/// Supported AutoHotkey v2 HID emulation actions.
/// </summary>
public enum HidActionType
{
    /// <summary>
    /// Sends AutoHotkey keystroke notation such as ^c or {Enter}.
    /// </summary>
    SendKeys,

    /// <summary>
    /// Types literal text verbatim using SendText.
    /// </summary>
    TypeText,

    /// <summary>
    /// Performs a mouse click at optional coordinates.
    /// </summary>
    MouseClick,

    /// <summary>
    /// Moves the mouse cursor to target coordinates.
    /// </summary>
    MouseMove,

    /// <summary>
    /// Activates a window matching the given title.
    /// </summary>
    ActivateWindow,

    /// <summary>
    /// Executes a custom AutoHotkey v2 script body.
    /// </summary>
    CustomScript
}
