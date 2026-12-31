namespace TetNet.Tools.Hid;

/// <summary>
/// Locates ydotool on Linux and verifies /dev/uinput or ydotoold permissions.
/// </summary>
public static class YdotoolLocator
{
    #region Public Methods

    /// <summary>
    /// Checks whether ydotool is installed and accessible.
    /// </summary>
    public static bool TryLocate(
        out string? ydotoolPath,
        out string? unavailableReason
    )
    {
        ydotoolPath = FindInPath("ydotool");
        if (ydotoolPath is null)
        {
            unavailableReason =
                "HID emulation is unavailable: 'ydotool' was not found in " +
                "PATH. Install it (e.g. 'sudo apt install ydotool' or " +
                "'sudo pacman -S ydotool') and start 'ydotoold'.";
            return false;
        }

        string? socketPath =
            Environment.GetEnvironmentVariable("YDOTOOL_SOCKET");
        bool hasSocket = !string.IsNullOrWhiteSpace(socketPath) &&
            File.Exists(socketPath);
        bool hasUinput = File.Exists("/dev/uinput");

        if (!hasSocket && !hasUinput)
        {
            unavailableReason =
                "HID emulation is unavailable: neither /dev/uinput nor " +
                "YDOTOOL_SOCKET is accessible. Suggestion: load the 'uinput' " +
                "kernel module ('sudo modprobe uinput') and start 'ydotoold'.";
            return false;
        }

        if (hasUinput && !CanOpenForWrite("/dev/uinput") && !hasSocket)
        {
            unavailableReason =
                "HID emulation is unavailable: permission denied accessing " +
                "/dev/uinput. Workaround: add your user to 'input' " +
                "('sudo usermod -aG input $USER'), add a udev rule, or " +
                "run 'ydotoold' as a system service.";
            return false;
        }

        unavailableReason = null;
        return true;
    }

    #endregion

    #region Private Helpers

    private static string? FindInPath(string binaryName)
    {
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv)) return null;

        foreach (string dir in pathEnv.Split(Path.PathSeparator))
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            string candidate = Path.Combine(dir, binaryName);
            if (File.Exists(candidate)) return candidate;
        }

        return null;
    }

    private static bool CanOpenForWrite(string path)
    {
        try
        {
            using FileStream fs = File.Open(
                path,
                FileMode.Open,
                FileAccess.Write,
                FileShare.ReadWrite
            );
            return true;
        }

        catch
        {
            return false;
        }
    }

    #endregion
}
