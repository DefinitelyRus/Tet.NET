# AI Disclosure

AI tools were used during the development of `gemini-worker-agent`.

## How AI Was Used

- **Code & Architecture**: AI coding assistants (Antigravity / Gemini) were used to scaffold projects, implement features (such as batch execution, token/cost tracking, and `GeminiWorker.Tools.Git`), and write unit tests.
- **Documentation & Tooling**: AI assisted with drafting `README.md`, `CONTRIBUTING.md`, `docs/changelog.md`, and CI/publish scripts.
- **Verification**: All generated code was compiled and verified locally with `dotnet build` and `dotnet test`, including `RepositoryComplianceTests`.

## Runtime AI Usage

`gemini-worker-agent` itself is a CLI and MCP server that delegates elementary tasks to Google Gemini API models. Model responses and tool calls are driven by the configured Gemini model and user-selected safety policies.
