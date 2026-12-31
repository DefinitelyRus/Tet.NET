using TetNet.Tools.Hid;
using TetNet.Tools.Hid.Models;

namespace TetNet.Tests;

/// <summary>
/// Unit tests verifying AutoHotkey v2 script generation.
/// </summary>
public sealed class HidToolTests
{
    #region Tests

    /// <summary>
    /// Verifies TypeText escapes quotes and includes v2 directive.
    /// </summary>
    [Fact]
    public void AhkScriptBuilder_TypeText_EscapesQuotes()
    {
        HidActionRequest request = new(
            Action: HidActionType.TypeText,
            Text: "Say \"hi\""
        );

        string script = AhkScriptBuilder.Build(request);

        Assert.Contains("#Requires AutoHotkey v2.0", script);
        Assert.Contains("SendText(\"Say `\"hi`\"\")", script);
    }

    /// <summary>
    /// Verifies MouseClick emits coordinates and button name.
    /// </summary>
    [Fact]
    public void AhkScriptBuilder_MouseClick_FormatsCoordinates()
    {
        HidActionRequest request = new(
            Action: HidActionType.MouseClick,
            Text: string.Empty,
            X: 120,
            Y: 240,
            Button: "Right"
        );

        string script = AhkScriptBuilder.Build(request);

        Assert.Contains("Click(120, 240, \"Right\")", script);
    }

    /// <summary>
    /// Verifies ActivateWindow wraps WinActivate in WinExist check.
    /// </summary>
    [Fact]
    public void AhkScriptBuilder_ActivateWindow_UsesWinExist()
    {
        HidActionRequest request = new(
            Action: HidActionType.ActivateWindow,
            Text: "Notepad"
        );

        string script = AhkScriptBuilder.Build(request);

        Assert.Contains("WinExist(\"Notepad\")", script);
        Assert.Contains("WinActivate(\"Notepad\")", script);
    }

    /// <summary>
    /// Verifies Docker detection when DOTNET_RUNNING_IN_CONTAINER is set.
    /// </summary>
    [Fact]
    public void HidEnvironment_DetectsDocker_WhenEnvVarSet()
    {
        const string key = "DOTNET_RUNNING_IN_CONTAINER";
        string? prev = Environment.GetEnvironmentVariable(key);
        try
        {
            Environment.SetEnvironmentVariable(key, "true");
            Assert.True(HidEnvironment.IsRunningInDocker());
        }
        finally
        {
            Environment.SetEnvironmentVariable(key, prev);
        }
    }

    /// <summary>
    /// Verifies ydotool CLI argument generation.
    /// </summary>
    [Fact]
    public void YdotoolCommandBuilder_BuildsExpectedArgs()
    {
        string[] typeArgs = YdotoolCommandBuilder.BuildArguments(
            "type",
            "hello"
        );
        string[] moveArgs = YdotoolCommandBuilder.BuildArguments(
            "mousemove",
            "100,200"
        );

        Assert.Equal(["type", "hello"], typeArgs);
        Assert.Equal(["mousemove", "100", "200"], moveArgs);
    }

    #endregion
}
