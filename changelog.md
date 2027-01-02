# Changelog

A chronological record of all changes, updates, and additions made to this project.

## Guidelines

- The logs must be sorted reverse-chronologically (nearest-first).
- Descriptions and changes must be written in plain English (minimize techno-jargon).
- Don't be too concise but don't be too verbose either.
- Changelogs are not always 1:1 with Git changes.
- Use the format template.

## Format Template

```markdown
### 12/31/2099

An optional short description of the changes made on this day should be written in place of this text. It should be no more than 1-3 sentences long. The description may be skipped if the changes are minimal and self-explanatory.

Changes:

- <Change 1>
- <Change 2>
- [...]
```

## Logs

### 01/02/2027

Fixed `.env` file discovery so `Swarm.Api` and compiled builds can locate API keys from the project folder.

Changes:

- Copy `.env` to the output directory on build and publish in `Swarm.Api.csproj`.
- Walk up parent directories from `AppContext.BaseDirectory` in `EnvApiKeyStoreLoader.ResolvePath` when `.env` is not in the current or base directory.
- Support optional `EnvFile` configuration in `Swarm.Api` (`Program.cs` and `ApiServiceFactory.cs`).
- Added task list `Documentation/tasks/tasks_007_fix-env-resolution.md`.
