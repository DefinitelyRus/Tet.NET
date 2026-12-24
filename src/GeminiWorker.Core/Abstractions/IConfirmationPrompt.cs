namespace GeminiWorker.Core.Abstractions;

/// <summary>
/// Requests interactive user approval before executing a checked action.
/// </summary>
public interface IConfirmationPrompt
{
    #region Methods

    /// <summary>
    /// Asks the user to approve or reject a specific tool action.
    /// </summary>
    /// <param name="toolName">Name of the tool requesting execution.</param>
    /// <param name="actionSummary">Preview of the action to execute.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if approved; otherwise false.</returns>
    Task<bool> ConfirmAsync(
        string toolName,
        string actionSummary,
        CancellationToken ct = default
    );

    #endregion
}
