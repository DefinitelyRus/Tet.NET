using System.Diagnostics;
using TetNet.Tools.Hid.Abstractions;

namespace TetNet.Tools.Hid;

/// <summary>
/// Linux HID backend backed by ydotool.
/// </summary>
public sealed class YdotoolHidBackend : IHidBackend
{
    #region Public Methods

    /// <inheritdoc />
    public bool IsAvailable(out string? unavailableReason)
    {
        if (HidEnvironment.IsRunningInDocker())
        {
            unavailableReason =
                "HID emulation is unavailable: running inside Docker.";
            return false;
        }

        if (!OperatingSystem.IsLinux())
        {
            unavailableReason =
                "ydotool HID backend is only available on Linux.";
            return false;
        }

        return YdotoolLocator.TryLocate(out _, out unavailableReason);
    }

    /// <inheritdoc />
    public async Task<(bool Success, string Message)> ExecuteCommandAsync(
        string action,
        string? argument,
        CancellationToken ct
    )
    {
        if (!YdotoolLocator.TryLocate(
                out string? ydotoolPath,
                out string? reason
            ) ||
            ydotoolPath is null)
        {
            return (false, reason ?? "ydotool is unavailable.");
        }

        string[] args = YdotoolCommandBuilder.BuildArguments(action, argument);
        ProcessStartInfo psi = new(ydotoolPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        using Process? process = Process.Start(psi);
        if (process is null)
        {
            return (false, "Failed to start ydotool process.");
        }

        await process.WaitForExitAsync(ct);
        string stderr = await process.StandardError.ReadToEndAsync(ct);
        if (process.ExitCode != 0)
        {
            string err = $"ydotool exited ({process.ExitCode}): {stderr}";
            return (false, err.Trim());
        }

        return (true, $"Executed ydotool {string.Join(' ', args)}");
    }

    #endregion
}
