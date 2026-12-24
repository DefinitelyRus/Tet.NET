using GeminiWorker.Core.Abstractions;

namespace GeminiWorker.Cli.Composition;

/// <summary>
/// Prompts on the console for approval during Standard safety mode.
/// Denies automatically when stdin is redirected or non-interactive.
/// </summary>
public sealed class ConsoleConfirmationPrompt : IConfirmationPrompt
{
    #region Fields

    private readonly bool _nonInteractive;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of
    /// <see cref="ConsoleConfirmationPrompt"/>.
    /// </summary>
    /// <param name="nonInteractive">True to skip prompting and deny.</param>
    public ConsoleConfirmationPrompt(bool nonInteractive)
    {
        _nonInteractive = nonInteractive;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(
        string toolName,
        string actionSummary,
        CancellationToken ct = default
    )
    {
        if (_nonInteractive || Console.IsInputRedirected)
        {
            return Task.FromResult(false);
        }

        Console.Error.WriteLine($"[CONFIRM] Tool: {toolName}");
        Console.Error.WriteLine(actionSummary);
        Console.Error.Write("Allow execution? [y/N]: ");
        string? answer = Console.ReadLine();
        bool approved = string.Equals(
            answer?.Trim(),
            "y",
            StringComparison.OrdinalIgnoreCase
        ) || string.Equals(
            answer?.Trim(),
            "yes",
            StringComparison.OrdinalIgnoreCase
        );
        return Task.FromResult(approved);
    }

    #endregion
}
