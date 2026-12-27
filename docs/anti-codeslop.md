# Anti-Codeslop Guidelines

This document outlines the pre-implementation, architecture, and quality checks
required before and during code changes in `gemini-worker-agent`.

## 1. Project Alignment

* **Check the README**: Confirm changes align with the root `README.md` and the
  relevant per-project `README.md`.
* **Check the Plan**: Follow the agreed scope and project boundaries. Do not
  add out-of-scope features or conflicting work.

## 2. Planning & Sanity Checks

* **Break Down Work**: Plan how each task and subtask will be implemented.
* **Question the Approach**: Check whether the plan overcomplicates things,
  adds tech debt, or fights existing patterns.
* **Adjust Before Proceeding**: Refine the plan before writing code.

## 3. Structure & Paradigm Consistency

* **Follow Project Structure**: Place each capability in its own `.csproj` under
  `src/` and keep tests in `tests/GeminiWorker.Tests`.
* **Keep the Paradigm Consistent**: Use clean OOP with explicit types and
  constructor injection throughout. Avoid mixing paradigms (no top-level
  statements in `Program.cs`).

## 4. Minimize Redundant Code

* **Avoid Duplication**: Do not re-engineer similar logic across projects.
* **Extract Shared Helpers**: Move shared logging, process execution, and JSON
  schema/argument helpers into `GeminiWorker.Core`.

## 5. Style Verification

* **Follow `docs/code_style.md`**: Ensure naming, formatting, explicit types,
  Allman braces, blank lines before `catch`, regions, XML docs, and SOLID rules
  are met.
* **No Remaining Warnings**: Build with `TreatWarningsAsErrors` enabled and
  resolve every compiler and analyzer warning before finishing.
