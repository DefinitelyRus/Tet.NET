namespace TetNet.Tools.Hid;

/// <summary>
/// Translates HID actions into ydotool CLI arguments.
/// </summary>
public static class YdotoolCommandBuilder
{
    #region Public Methods

    /// <summary>
    /// Builds ydotool CLI arguments for the given action and optional argument.
    /// </summary>
    public static string[] BuildArguments(string action, string? argument)
    {
        string normalized = action.Trim().ToLowerInvariant();
        return normalized switch
        {
            "type" => ["type", argument ?? string.Empty],
            "key" => ["key", argument ?? string.Empty],
            "mousemove" => BuildMouseMoveArgs(argument),
            "click" => ["click", argument ?? "0xC0"],
            _ => [normalized, argument ?? string.Empty]
        };
    }

    #endregion

    #region Private Helpers

    private static string[] BuildMouseMoveArgs(string? argument)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            return ["mousemove", "0", "0"];
        }

        string[] parts = argument.Split(
            [' ', ','],
            StringSplitOptions.RemoveEmptyEntries
        );
        if (parts.Length >= 2)
        {
            return ["mousemove", parts[0], parts[1]];
        }

        return ["mousemove", parts[0], "0"];
    }

    #endregion
}
