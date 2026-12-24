# GeminiWorker.Tools.FileSystem

Provides basic local filesystem operations for elementary worker tasks.

## Tools

- `fs_read_file` — Reads a file or 1-based line range (read-only).
- `fs_list_directory` — Lists directory entries with glob filtering
  (read-only).
- `fs_search_text` — Searches file contents by literal or regex query
  (read-only).
- `fs_write_file` — Writes or appends UTF-8 text (`RequiresSafetyCheck = true`).

## Dependencies

- `GeminiWorker.Core`
