# Tasks 261231-003

## Current Status

`TetNet.Tools.Hid` only supports Windows via AutoHotkey (`AhkLocator` and `AhkScriptBuilder`) and has no Docker container detection or Linux support.

## Tasks Summary

1. Add Docker Environment Detection
2. Introduce `IHidBackend` Abstraction
3. Implement `AutoHotkeyHidBackend` and `YdotoolHidBackend`
4. Update `HidEmulationTool` to Select Backend

## Tasks

### Task 1: Add Docker Environment Detection

Running HID emulation inside a Docker container will fail because the container has no host display or input device access.

Add a helper to detect Docker environments so HID emulation can be marked unavailable immediately.

1. Create `HidEnvironment.IsRunningInDocker()` in `TetNet.Tools.Hid`.
2. Return `true` if `Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER")` is `"true"` or `"1"`, or if `File.Exists("/.dockerenv")` is true.

### Task 2: Introduce `IHidBackend` Abstraction

`HidEmulationTool` is tightly coupled to AutoHotkey.

Extract a platform backend interface so Windows and Linux implementations can be swapped cleanly.

1. Create `src/TetNet.Tools.Hid/Abstractions/IHidBackend.cs`.
2. Define `bool IsAvailable(out string? unavailableReason)`.
3. Define `Task<HidExecutionResult> ExecuteAsync(HidActionRequest request, CancellationToken ct)`.

### Task 3: Implement `AutoHotkeyHidBackend` and `YdotoolHidBackend`

Windows uses AutoHotkey, while Linux needs `ydotool` to emulate keyboard and mouse input. `ydotool` is a generic Linux command-line automation tool that works on both X11 and Wayland via `/dev/uinput`.

Implement both backends behind `IHidBackend`.

1. Create `AutoHotkeyHidBackend` wrapping `AhkLocator.cs` and `AhkScriptBuilder.cs`:
    - Available only when `OperatingSystem.IsWindows()`, not in Docker, and `AhkLocator` finds AutoHotkey.
2. Create `YdotoolLocator.cs` to check `PATH` for `ydotool` and verify `/dev/uinput` or `ydotoold` socket accessibility.
3. Create `YdotoolCommandBuilder.cs` to translate `HidActionRequest` into `ydotool` CLI invocations (such as `ydotool type`, `ydotool key`, `ydotool mousemove`, and `ydotool click`).
4. Create `YdotoolHidBackend` using `YdotoolLocator` and `YdotoolCommandBuilder`:
    - Available only when `OperatingSystem.IsLinux()`, not in Docker, and `ydotool` is found.

### Task 4: Update `HidEmulationTool` to Select Backend

`HidEmulationTool` must choose the right backend at runtime and report clear errors when HID is unavailable.

Update `HidEmulationTool.cs` to use `HidEnvironment` and `IHidBackend`.

1. Select `AutoHotkeyHidBackend` on Windows or `YdotoolHidBackend` on Linux.
2. Check `HidEnvironment.IsRunningInDocker()` and `backend.IsAvailable(out var reason)`.
3. If unavailable, return a structured failure/status result stating `"HID emulation is unavailable: running inside a Docker container"` (or the missing binary reason) so callers know not to retry.

## Affected File(s)

1. `src/TetNet.Tools.Hid/Abstractions/IHidBackend.cs`
2. `src/TetNet.Tools.Hid/HidEnvironment.cs`
3. `src/TetNet.Tools.Hid/AutoHotkeyHidBackend.cs`
4. `src/TetNet.Tools.Hid/YdotoolLocator.cs`
5. `src/TetNet.Tools.Hid/YdotoolCommandBuilder.cs`
6. `src/TetNet.Tools.Hid/YdotoolHidBackend.cs`
7. `src/TetNet.Tools.Hid/HidEmulationTool.cs`
