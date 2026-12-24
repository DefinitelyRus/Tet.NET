using GeminiWorker.Core.Abstractions;
using GeminiWorker.Core.Models;

namespace GeminiWorker.Core.Configuration;

/// <summary>
/// Loads personality presets stored as Markdown files in personalities/.
/// </summary>
public sealed class MarkdownPersonalityLoader : IPersonalityLoader
{
    #region Constants

    private const string FolderName = "personalities";

    #endregion

    #region Fields

    private readonly string? _explicitDirectory;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of <see cref="MarkdownPersonalityLoader"/>.
    /// </summary>
    /// <param name="explicitDirectory">Optional custom directory path.</param>
    public MarkdownPersonalityLoader(string? explicitDirectory = null)
    {
        _explicitDirectory = explicitDirectory;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public IReadOnlyList<string> ListNames()
    {
        string? directory = ResolveDirectory();
        if (directory is null) return [];

        string[] files = Directory.GetFiles(directory, "*.md");
        List<string> names = files
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return names;
    }

    /// <inheritdoc />
    public PersonalityProfile Load(string name)
    {
        string normalized = string.IsNullOrWhiteSpace(name) ? "default" : name;
        string? directory = ResolveDirectory();
        if (directory is null)
        {
            return CreateFallback(normalized);
        }

        string filePath = Path.Combine(directory, $"{normalized}.md");
        if (!File.Exists(filePath))
        {
            return CreateFallback(normalized);
        }

        string instruction = File.ReadAllText(filePath).Trim();
        PersonalityProfile profile = new(
            Name: normalized,
            SystemInstruction: instruction,
            SourcePath: filePath
        );
        return profile;
    }

    #endregion

    #region Private Helpers

    private string? ResolveDirectory()
    {
        if (!string.IsNullOrWhiteSpace(_explicitDirectory))
        {
            return Directory.Exists(_explicitDirectory)
                ? _explicitDirectory
                : null;
        }

        string cwdCandidate = Path.Combine(
            Directory.GetCurrentDirectory(),
            FolderName
        );
        if (Directory.Exists(cwdCandidate)) return cwdCandidate;

        string baseCandidate = Path.Combine(
            AppContext.BaseDirectory,
            FolderName
        );
        return Directory.Exists(baseCandidate) ? baseCandidate : null;
    }

    private static PersonalityProfile CreateFallback(string name)
    {
        string instruction =
            "You are a concise, pragmatic worker agent. " +
            "Execute delegated tasks accurately using available tools.";
        PersonalityProfile fallback = new(
            Name: name,
            SystemInstruction: instruction,
            SourcePath: "built-in"
        );
        return fallback;
    }

    #endregion
}
