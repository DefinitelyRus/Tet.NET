namespace TetNet.Tools.Hid;

/// <summary>
/// Detects runtime environment constraints for HID emulation.
/// </summary>
public static class HidEnvironment
{
    #region Public Methods

    /// <summary>
    /// Returns true when running inside a Docker container.
    /// </summary>
    public static bool IsRunningInDocker()
    {
        string? env = Environment.GetEnvironmentVariable(
            "DOTNET_RUNNING_IN_CONTAINER"
        );
        if (string.Equals(env, "true", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(env, "1", StringComparison.Ordinal))
        {
            return true;
        }

        return File.Exists("/.dockerenv");
    }

    #endregion
}
