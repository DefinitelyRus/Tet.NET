using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Abstractions;

/// <summary>
/// Loads worker configuration from disk or returns defaults.
/// </summary>
public interface IConfigLoader
{
    #region Methods

    /// <summary>
    /// Loads <see cref="WorkerConfig"/> from the optional explicit path.
    /// </summary>
    /// <param name="explicitPath">Optional path to a JSON config file.</param>
    /// <returns>Loaded or default worker configuration.</returns>
    WorkerConfig Load(string? explicitPath = null);

    #endregion
}
