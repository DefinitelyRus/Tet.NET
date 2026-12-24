# GeminiWorker.Tools.Hid

Provides Windows HID emulation (`hid_autohotkey`) by generating and running
AutoHotkey v2 scripts.

## Capabilities

- Supports `SendKeys`, `TypeText`, `MouseClick`, `MouseMove`, `ActivateWindow`,
  and `CustomScript`.
- Locates AutoHotkey v2 via `WorkerConfig.AutoHotkeyPath`, `PATH`, or
  `C:\Program Files\AutoHotkey\v2\AutoHotkey64.exe`.
- Includes the generated script inside `DescribeAction` so `--dry-run` previews
  exact AHK v2 output without executing it.
- Deletes temporary `.ahk` files in a `finally` block.
- Marks `RequiresSafetyCheck = true`.

## Dependencies

- `GeminiWorker.Core`
