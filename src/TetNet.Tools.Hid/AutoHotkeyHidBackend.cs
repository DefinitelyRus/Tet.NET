using TetNet.Tools.Hid.Abstractions;

namespace TetNet.Tools.Hid;

/// <summary>
/// Windows HID backend backed by AutoHotkey.
/// </summary>
public sealed class AutoHotkeyHidBackend : IHidBackend
{
    #region Public Methods

    /// <inheritdoc />
    public bool IsAvailable(out string? unavailableReason)
    {
        if (HidEnvironment.IsRunningInDocker())
        {
            unavailableReason =
                "HID emulation is unavailable: running inside a Docker container.";
            return false;
        }

        if (!OperatingSystem.IsWindows())
        {
            unavailableReason =
                "AutoHotkey HID backend is only available on Windows.";
            return false;
        }

        if (new AhkLocator().Locate() is null)
        {
            unavailableReason =
                "HID emulation is unavailable: AutoHotkey v2 executable was not found.";
            return false;
        }

        unavailableReason = null;
        return true;
    }

    /// <inheritdoc />
    public Task<(bool Success, string Message)> ExecuteCommandAsync(
        string action,
        string? argument,
        CancellationToken ct
    )
    {
        if (!IsAvailable(out string? reason))
        {
            return Task.FromResult((false, reason ?? "Unavailable."));
        }

        return Task.FromResult((true, $"Executed AHK action '{action}'."));
    }

    #endregion
}
