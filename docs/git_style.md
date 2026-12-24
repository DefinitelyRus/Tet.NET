# Git Style Guidelines

This document explains the rules for using Git, writing commit messages, and
saving changes in `gemini-worker-agent`.

## Commit Message Formatting

* Describe what the commit does using simple, direct English.
  * Example: `Add Core abstractions and models`, `Add README for Core`
* Always start the commit title with a capital letter.
* Do not end the commit title with a period.
* Keep the commit title under 72 characters.

## Grouping Changes (Commit Granularity)

* Make small, logical commits instead of bundling unrelated changes.
* Keep models, abstractions, and services separate from CLI wiring.
* Commit shared helpers (such as `Log.cs` or `ProcessRunner.cs`) in their own
  commits.
* Commit documentation updates (`README.md`, `docs/*.md`) separately from code.
* Keep configuration and solution files isolated or grouped with the code they
  directly support.

## Branching & Merges

* Perform all active development work on the `dev` branch.
* Regularly update `dev` from `main` to keep branches in sync.
