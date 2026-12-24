using System.Text.RegularExpressions;

namespace GeminiWorker.Tests;

/// <summary>
/// Automated verification of repository documentation and style rules.
/// </summary>
public sealed class RepositoryComplianceTests
{
    #region Tests

    /// <summary>
    /// Verifies required docs and per-csproj README files exist.
    /// </summary>
    [Fact]
    public void Repository_HasRequiredDocsAndProjectReadmes()
    {
        string root = LocateRepoRoot();
        string[] requiredDocs =
        [
            "README.md",
            Path.Combine("docs", "code_style.md"),
            Path.Combine("docs", "git_style.md"),
            Path.Combine("docs", "anti-codeslop.md")
        ];

        foreach (string relPath in requiredDocs)
        {
            string fullPath = Path.Combine(root, relPath);
            Assert.True(File.Exists(fullPath), $"Missing {relPath}");
        }

        string[] csprojFiles = Directory.GetFiles(
            root,
            "*.csproj",
            SearchOption.AllDirectories
        );
        Assert.NotEmpty(csprojFiles);

        foreach (string csproj in csprojFiles)
        {
            string projectDir = Path.GetDirectoryName(csproj)!;
            string readme = Path.Combine(projectDir, "README.md");
            Assert.True(
                File.Exists(readme),
                $"Missing README.md for {Path.GetFileName(csproj)}"
            );
            string text = File.ReadAllText(readme);
            Assert.False(string.IsNullOrWhiteSpace(text));
        }
    }

    /// <summary>
    /// Verifies C# source files obey var, null-check, line-length, and
    /// catch blank-line rules.
    /// </summary>
    [Fact]
    public void CSharpFiles_FollowCodeStyleRules()
    {
        string root = LocateRepoRoot();
        List<string> violations = new();
        IEnumerable<string> csFiles = Directory.EnumerateFiles(
            root,
            "*.cs",
            SearchOption.AllDirectories
        )
            .Where(path => !IsBuildArtifact(path));

        Regex varRegex = new(@"\bvar\s+[A-Za-z0-9_]+\s*=");
        Regex nullEqRegex = new(@"(==|!=)\s*null\b");

        foreach (string file in csFiles)
        {
            string rel = Path.GetRelativePath(root, file);
            string[] lines = File.ReadAllLines(file);
            CheckFileLines(rel, lines, varRegex, nullEqRegex, violations);
        }

        string detail = string.Join(Environment.NewLine, violations);
        Assert.True(violations.Count == 0, detail);
    }

    #endregion

    #region Private Helpers

    private static void CheckFileLines(
        string rel,
        string[] lines,
        Regex varRegex,
        Regex nullEqRegex,
        List<string> violations
    )
    {
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index];
            string trimmed = line.Trim();
            int lineNum = index + 1;

            bool isLogOrPrint = trimmed.Contains("Log.Me")
                || trimmed.Contains("Log.Warn")
                || trimmed.Contains("Log.Err")
                || trimmed.Contains("Console.Write");

            if (!isLogOrPrint && line.Length > 80)
            {
                violations.Add($"{rel}:{lineNum} line length {line.Length}");
            }

            bool isComment = trimmed.StartsWith("//", StringComparison.Ordinal);
            if (!isComment && varRegex.IsMatch(line))
            {
                violations.Add($"{rel}:{lineNum} uses var");
            }

            if (!isComment && nullEqRegex.IsMatch(line))
            {
                violations.Add($"{rel}:{lineNum} uses null equality check");
            }

            if (trimmed.StartsWith("catch", StringComparison.Ordinal) &&
                index > 0)
            {
                string previous = lines[index - 1].Trim();
                if (previous.Length > 0)
                {
                    violations.Add($"{rel}:{lineNum} missing blank line");
                }
            }
        }
    }

    private static bool IsBuildArtifact(string path)
    {
        string normalized = path.Replace('\\', '/');
        return normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase);
    }

    private static string LocateRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string slnx = Path.Combine(
                dir.FullName,
                "gemini-worker-agent.slnx"
            );
            if (File.Exists(slnx)) return dir.FullName;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repo root.");
    }

    #endregion
}
