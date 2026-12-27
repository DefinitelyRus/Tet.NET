# Contributing

Thank you for contributing to `gemini-worker-agent`.

## Prerequisites

- .NET 10 SDK (LTS)
- Git

## Local Development

Build the solution:

```powershell
dotnet build
```

Run all unit, integration, and repository compliance tests:

```powershell
dotnet test
```

## Guidelines

- Follow [Code Style](docs/code_style.md) (including the 80-character line limit and XML documentation comments on public types/members).
- Follow [Git Style](docs/git_style.md) for commit messages.
- Keep [Anti-Codeslop](docs/anti-codeslop.md) rules in mind.
- Every `.csproj` under `src/` and `tests/` must have its own `README.md`.
