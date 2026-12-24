using System.Text;
using GeminiWorker.Tools.Hid.Models;

namespace GeminiWorker.Tools.Hid;

/// <summary>
/// Builds AutoHotkey v2 script content for <see cref="HidActionRequest"/>.
/// </summary>
public static class AhkScriptBuilder
{
    #region Public Methods

    /// <summary>
    /// Generates a complete AutoHotkey v2 script for the given request.
    /// </summary>
    /// <param name="request">Parsed HID action request.</param>
    /// <returns>AutoHotkey v2 script source text.</returns>
    public static string Build(HidActionRequest request)
    {
        StringBuilder builder = new();
        builder.AppendLine("#Requires AutoHotkey v2.0");
        builder.AppendLine("#SingleInstance Force");
        builder.AppendLine();

        string body = request.Action switch
        {
            HidActionType.SendKeys => BuildSendKeys(request.Text),
            HidActionType.TypeText => BuildTypeText(request.Text),
            HidActionType.MouseClick => BuildMouseClick(request),
            HidActionType.MouseMove => BuildMouseMove(request),
            HidActionType.ActivateWindow => BuildActivateWindow(request.Text),
            HidActionType.CustomScript => request.Text,
            _ => throw new ArgumentOutOfRangeException(nameof(request))
        };

        builder.AppendLine(body);
        return builder.ToString().TrimEnd();
    }

    #endregion

    #region Private Helpers

    private static string BuildSendKeys(string keys)
    {
        string escaped = EscapeAhkString(keys);
        return $"Send(\"{escaped}\")";
    }

    private static string BuildTypeText(string text)
    {
        string escaped = EscapeAhkString(text);
        return $"SendText(\"{escaped}\")";
    }

    private static string BuildMouseClick(HidActionRequest request)
    {
        string button = string.IsNullOrWhiteSpace(request.Button)
            ? "Left"
            : EscapeAhkString(request.Button);
        if (request.X is not null && request.Y is not null)
        {
            return $"Click({request.X}, {request.Y}, \"{button}\")";
        }

        return $"Click(\"{button}\")";
    }

    private static string BuildMouseMove(HidActionRequest request)
    {
        int x = request.X ?? 0;
        int y = request.Y ?? 0;
        return $"MouseMove({x}, {y})";
    }

    private static string BuildActivateWindow(string title)
    {
        string escaped = EscapeAhkString(title);
        StringBuilder sb = new();
        sb.AppendLine($"if WinExist(\"{escaped}\")");
        sb.AppendLine("{");
        sb.AppendLine($"    WinActivate(\"{escaped}\")");
        sb.AppendLine("}");
        return sb.ToString().TrimEnd();
    }

    private static string EscapeAhkString(string input)
    {
        return input
            .Replace("`", "``")
            .Replace("\"", "`\"")
            .Replace("\r", "`r")
            .Replace("\n", "`n");
    }

    #endregion
}
