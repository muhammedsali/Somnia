# G1/G2 Output Shortcuts Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let keyboard macros switch to the active speakers or headphones endpoint.

**Architecture:** Add global `Ctrl+Alt+1` and `Ctrl+Alt+2` shortcuts to the existing low-level keyboard hook. Resolve Realtek speakers and the Razer Barracuda headset by unique friendly-name fragments; otherwise show the existing output-device error dialog.

**Tech Stack:** C#, WPF, xUnit, existing NAudio/Core Audio output service.

**Spec:** [2026-12-19-output-device-switcher-design.md](../specs/2026-12-19-output-device-switcher-design.md)

## Global Constraints

- `Ctrl+Alt+1` targets the unique active endpoint whose name contains `Realtek(R) Audio`; `Ctrl+Alt+2` targets the unique active endpoint whose name contains `Razer Barracuda`.
- Do not infer vendor-specific G-key codes or add a keyboard dependency.
- Do not choose arbitrarily when no unique named endpoint matches; Windows currently reports both target endpoints as Speakers.
- Keep switching failures visible through the existing output-device error dialog and logger.

## Review Focus

- Other keys, missing modifiers, or extra modifiers must not trigger a device switch.
- Missing or ambiguous endpoint types must produce an explicit error rather than a silent or arbitrary switch.
- Repeated key-down events while a shortcut is held must not schedule repeated switches.

---

### Task 1: Add macro-compatible output shortcuts

**Files:**
- Create: `FluentFlyoutWPF/Classes/AudioOutputDeviceShortcut.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Create: `FluentFlyout.Tests/AudioOutputDeviceShortcutTests.cs`

**Interfaces:**
- Produce `AudioOutputDeviceShortcut.TryGetTarget(int virtualKey, bool controlPressed, bool altPressed, bool shiftPressed, bool windowsKeyPressed, out AudioOutputDeviceShortcutTarget target)`.
- Produce `AudioOutputDeviceShortcut.ResolveUniqueDevice(IReadOnlyList<AudioOutputDevice> devices, AudioOutputDeviceShortcutTarget target)`, which returns the sole name-matching device or throws `InvalidOperationException`.

- [x] **Step 1: Write focused failing tests** for the Ctrl+Alt+1/Realtek mapping, Ctrl+Alt+2/Razer mapping, ignored wrong or modified key combinations, unique friendly-name resolution even when Windows reports Speakers, and missing/ambiguous endpoint errors.
- [x] **Step 2: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj --filter FullyQualifiedName~AudioOutputDeviceShortcutTests` and verify the tests fail because the helper does not exist.**
- [x] **Step 3: Implement the helper and connect the existing keyboard hook.** Defer device enumeration and switching to the WPF dispatcher; suppress the recognized shortcut keys while held; use the existing `AudioOutputDeviceService` and `ShowOutputDeviceError`.
- [x] **Step 4: Run the focused tests and verify they pass.**
- [x] **Step 5: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj` and `dotnet build FluentFlyoutWPF\FluentFlyout.csproj -c "GitHub Release" -p:Platform=x64`; verify both succeed.**
