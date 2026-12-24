using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Abstractions;

/// <summary>
/// Discovers and loads personality presets from Markdown files.
/// </summary>
public interface IPersonalityLoader
{
    #region Methods

    /// <summary>
    /// Lists all available personality preset names.
    /// </summary>
    /// <returns>Sorted collection of preset names.</returns>
    IReadOnlyList<string> ListNames();

    /// <summary>
    /// Loads a named personality preset.
    /// </summary>
    /// <param name="name">Preset name without the .md extension.</param>
    /// <returns>Loaded personality profile.</returns>
    PersonalityProfile Load(string name);

    #endregion
}
