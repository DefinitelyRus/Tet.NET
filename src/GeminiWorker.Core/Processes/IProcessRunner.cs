namespace GeminiWorker.Core.Processes;

/// <summary>
/// Executes OS processes and captures their output streams.
/// </summary>
public interface IProcessRunner
{
    #region Methods

    /// <summary>
    /// Runs a process asynchronously according to the request settings.
    /// </summary>
    /// <param name="request">Process execution request parameters.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The captured process execution result.</returns>
    Task<ProcessRunResult> RunAsync(
        ProcessRunRequest request,
        CancellationToken ct = default
    );

    #endregion
}
