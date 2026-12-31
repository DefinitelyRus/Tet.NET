namespace TetNet.Tools.Hid.Abstractions;

/// <summary>
/// Platform-specific HID emulation backend.
/// </summary>
public interface IHidBackend
{
    #region Methods

    /// <summary>
    /// Returns true if the backend is ready to execute HID actions.
    /// </summary>
    bool IsAvailable(out string? unavailableReason);

    /// <summary>
    /// Executes a single HID command string (e.g. type, key, mousemove, click).
    /// </summary>
    Task<(bool Success, string Message)> ExecuteCommandAsync(
        string action,
        string? argument,
        CancellationToken ct
    );

    #endregion
}
