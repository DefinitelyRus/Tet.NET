# GeminiWorker.Tools.Shell

Provides command-line execution (`shell_execute`) using `IProcessRunner` from
`GeminiWorker.Core`.

## Capabilities

- Supports `pwsh` (default on Windows), `cmd`, and `sh` (default on Unix).
- Accepts optional `workingDirectory` and `timeoutSeconds`.
- Returns formatted exit code, stdout, and stderr.
- Marks `RequiresSafetyCheck = true` so `ISafetyPolicy` checks every command.

## Dependencies

- `GeminiWorker.Core`
