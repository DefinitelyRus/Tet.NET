namespace GeminiWorker.Core.Models;

/// <summary>
/// Represents a loaded personality preset supplying system instructions.
/// </summary>
/// <param name="Name">Preset identifier derived from the filename.</param>
/// <param name="SystemInstruction">Instruction text sent to Gemini.</param>
/// <param name="SourcePath">File path where the preset was loaded.</param>
public sealed record PersonalityProfile(
    string Name,
    string SystemInstruction,
    string SourcePath
);
