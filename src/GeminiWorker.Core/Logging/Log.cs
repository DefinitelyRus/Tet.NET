using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace GeminiWorker.Core.Logging;

/// <summary>
/// Provides static trace logging helpers with call-stack context.
/// </summary>
public static class Log
{
    #region Fields

    private static readonly object SyncRoot = new();
    private static TextWriter _writer = Console.Out;
    private static bool _enabled = true;

    #endregion

    #region Types

    /// <summary>
    /// Severity level for a logged message.
    /// </summary>
    public enum Mode
    {
        /// <summary>
        /// Standard informational message.
        /// </summary>
        Message,

        /// <summary>
        /// Warning message indicating a potential issue.
        /// </summary>
        Warning,

        /// <summary>
        /// Error message indicating a failure.
        /// </summary>
        Error
    }

    #endregion

    #region Configuration

    /// <summary>
    /// Sets the target output writer for log messages.
    /// </summary>
    /// <param name="writer">Writer receiving formatted log lines.</param>
    public static void SetWriter(TextWriter writer)
    {
        lock (SyncRoot)
        {
            _writer = writer;
        }
    }

    /// <summary>
    /// Enables or disables global log output.
    /// </summary>
    /// <param name="enabled">True to emit logs; false to suppress.</param>
    public static void SetEnabled(bool enabled)
    {
        lock (SyncRoot)
        {
            _enabled = enabled;
        }
    }

    #endregion

    #region Static Logging

    /// <summary>
    /// Logs a message with caller context to the configured writer.
    /// </summary>
    /// <param name="message">The message text to log.</param>
    /// <param name="printAs">Severity level of the message.</param>
    /// <param name="frameDepth">Stack frames to skip.</param>
    /// <param name="printTrace">True to print intermediate frames.</param>
    /// <param name="filePath">Caller source file path.</param>
    /// <param name="line">Caller source line number.</param>
    public static void Message(
        string message,
        Mode printAs,
        int frameDepth,
        bool printTrace,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (!_enabled) return;

        StackTrace trace = new(frameDepth, true);
        StackFrame[]? frames = trace.GetFrames();
        if (frames is null || frames.Length == 0)
        {
            WriteLine(message);
            return;
        }

        GetDepth(out StackFrame[] relevantFrames);
        string insert = GetSeverityPrefix(printAs);

        if (relevantFrames.Length == 0)
        {
            string fileName = Path.GetFileName(filePath);
            string prefix = $"[{fileName} @ line {line}]";
            WriteLine($"{prefix} {insert}{message}");
            return;
        }

        WriteFrames(
            relevantFrames,
            insert,
            message,
            printTrace,
            filePath,
            line
        );
    }

    /// <summary>
    /// Logs an informational message.
    /// </summary>
    /// <param name="message">The message text to log.</param>
    /// <param name="enabled">True to emit this entry.</param>
    /// <param name="printTrace">True to print the stack trace.</param>
    public static void Me(
        string? message,
        bool enabled = true,
        bool printTrace = false
    )
    {
        if (!enabled || !_enabled) return;
        Message(message ?? string.Empty, Mode.Message, 2, printTrace);
    }

    /// <summary>
    /// Logs an informational message using a deferred factory.
    /// </summary>
    /// <param name="messageFactory">Factory producing the message.</param>
    /// <param name="enabled">True to emit this entry.</param>
    /// <param name="printTrace">True to print the stack trace.</param>
    public static void Me(
        Func<string> messageFactory,
        bool enabled = true,
        bool printTrace = false
    )
    {
        if (!enabled || !_enabled) return;
        Message(messageFactory(), Mode.Message, 2, printTrace);
    }

    /// <summary>
    /// Logs a warning message.
    /// </summary>
    /// <param name="message">The warning text to log.</param>
    /// <param name="enabled">True to emit this entry.</param>
    /// <param name="printTrace">True to print the stack trace.</param>
    public static void Warn(
        string? message,
        bool enabled = true,
        bool printTrace = false
    )
    {
        if (!enabled || !_enabled) return;
        Message(message ?? string.Empty, Mode.Warning, 2, printTrace);
    }

    /// <summary>
    /// Logs a warning message using a deferred factory.
    /// </summary>
    /// <param name="messageFactory">Factory producing the warning.</param>
    /// <param name="enabled">True to emit this entry.</param>
    /// <param name="printTrace">True to print the stack trace.</param>
    public static void Warn(
        Func<string> messageFactory,
        bool enabled = true,
        bool printTrace = false
    )
    {
        if (!enabled || !_enabled) return;
        Message(messageFactory(), Mode.Warning, 2, printTrace);
    }

    /// <summary>
    /// Logs an error message.
    /// </summary>
    /// <param name="message">The error text to log.</param>
    /// <param name="enabled">True to emit this entry.</param>
    /// <param name="printTrace">True to print the stack trace.</param>
    public static void Err(
        string? message,
        bool enabled = true,
        bool printTrace = false
    )
    {
        if (!enabled || !_enabled) return;
        Message(message ?? string.Empty, Mode.Error, 2, printTrace);
    }

    /// <summary>
    /// Logs an error message using a deferred factory.
    /// </summary>
    /// <param name="messageFactory">Factory producing the error.</param>
    /// <param name="enabled">True to emit this entry.</param>
    /// <param name="printTrace">True to print the stack trace.</param>
    public static void Err(
        Func<string> messageFactory,
        bool enabled = true,
        bool printTrace = false
    )
    {
        if (!enabled || !_enabled) return;
        Message(messageFactory(), Mode.Error, 2, printTrace);
    }

    /// <summary>
    /// Collects stack frames outside system and logging namespaces.
    /// </summary>
    /// <param name="relevantFrames">Filtered frames in outer order.</param>
    /// <returns>The count of relevant frames.</returns>
    public static int GetDepth(out StackFrame[] relevantFrames)
    {
        StackTrace trace = new(1, true);
        StackFrame[]? frames = trace.GetFrames();
        relevantFrames = [];
        if (frames is null || frames.Length == 0) return 0;

        relevantFrames =
        [
            .. frames
                .Where(IsRelevantFrame)
                .Reverse()
        ];

        return relevantFrames.Length;
    }

    #endregion

    #region Private Helpers

    private static string GetSeverityPrefix(Mode printAs)
    {
        return printAs switch
        {
            Mode.Warning => "WARN: ",
            Mode.Error => "ERROR: ",
            _ => string.Empty
        };
    }

    private static bool IsRelevantFrame(StackFrame frame)
    {
        MethodBase? method = frame.GetMethod();
        Type? type = method?.DeclaringType;
        if (type is null) return false;

        string? ns = type.Namespace;
        if (string.IsNullOrEmpty(ns)) return true;

        bool isSystem = ns.StartsWith("System", StringComparison.Ordinal);
        bool isMs = ns.StartsWith("Microsoft", StringComparison.Ordinal);
        bool isLogger = type.Name == nameof(Log);
        return !isSystem && !isMs && !isLogger;
    }

    private static void WriteFrames(
        StackFrame[] relevantFrames,
        string insert,
        string message,
        bool printTrace,
        string filePath,
        int line
    )
    {
        int depth = 0;
        foreach (StackFrame frame in relevantFrames)
        {
            string prefix = FormatFramePrefix(frame, depth, filePath, line);
            bool isLast = depth == relevantFrames.Length - 1;

            if (isLast)
            {
                WriteLine($"{prefix} {insert}{message}");
            }
            else if (printTrace)
            {
                WriteLine(prefix);
            }

            depth++;
        }
    }

    private static string FormatFramePrefix(
        StackFrame frame,
        int depth,
        string filePath,
        int line
    )
    {
        string indent = new(' ', depth);
        MethodBase? method = frame.GetMethod();

        if (method is null)
        {
            string fileName = Path.GetFileName(filePath);
            return $"{indent}[{fileName} @ line {line}]";
        }

        string className = method.DeclaringType?.Name ?? "UNKNOWN_CLASS";
        string methodName = method.Name;
        int frameLine = frame.GetFileLineNumber();
        string lineText = frameLine > 0 ? frameLine.ToString() : "?";
        return $"{indent}[{className}.{methodName}:{lineText}]";
    }

    private static void WriteLine(string text)
    {
        lock (SyncRoot)
        {
            _writer.WriteLine(text);
        }
    }

    #endregion
}
