namespace GeminiWorker.Tools.Hid.Abstractions;

/// <summary>
/// Locates the AutoHotkey v2 executable on the host system.
/// </summary>
public interface IAhkLocator
{
    #region Methods

    /// <summary>
    /// Attempts to find a valid AutoHotkey v2 executable path.
    /// </summary>
    /// <returns>Executable path, or null if not found.</returns>
    string? Locate();

    #endregion
}
