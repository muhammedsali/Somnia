# Output Device Switcher Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a headphone/speaker button to the media flyout that lets users select an active Windows playback device.

**Architecture:** Add an injectable output-device service that lists active NAudio render endpoints and changes the Windows default render endpoint through Core Audio policy configuration. Bind it into the existing volume mixer view model and expose its device picker from the media flyout's playback-controls row.

**Tech Stack:** C#, WPF/XAML, NAudio, Windows Core Audio COM, xUnit.

**Spec:** [2026-12-19-output-device-switcher-design.md](../specs/2026-12-19-output-device-switcher-design.md)

## Global Constraints

- Include all active playback endpoints; do not limit the picker to devices identified as headphones or speakers.
- Preserve the separate volume flyout's volume/mute controls and existing media playback behavior.
- Do not add a package unless existing Windows/NAudio APIs prove insufficient.
- Keep device switching available in the free GitHub build.
- Report switching failures through the existing logging/UI patterns; do not silently fail.
- Set the selected endpoint as default for Console, Multimedia, and Communications roles.

## Review Focus

- A selected endpoint is removed or disabled before switching; the operation must fail visibly and leave the UI showing the actual default.
- A device is already selected; choosing it again must not create stale or incorrect state.
- The computer has no active playback endpoint; disable the picker rather than opening an empty menu.
- Switching the default playback route must refresh the existing master-volume binding to the new endpoint.
- A failed native Core Audio call must not be reported as a successful switch.

---

### Task 1: Add a testable output-device service

**Files:**
- Create: `FluentFlyoutWPF/Classes/AudioOutputDeviceService.cs`
- Create: `FluentFlyoutWPF/Models/AudioOutputDevice.cs`
- Modify: `FluentFlyoutWPF/AssemblyInfo.cs`
- Create: `FluentFlyout.Tests/FluentFlyout.Tests.csproj`
- Create: `FluentFlyout.Tests/AudioOutputDeviceServiceTests.cs`
- Modify: `FluentFlyout.sln`

**Interfaces:**
- Produce `AudioOutputDevice(string Id, string Name, AudioEndpointType Type)`.
- Produce `IAudioOutputDeviceService` with `IReadOnlyList<AudioOutputDevice> GetAvailableDevices()`, `string? GetDefaultDeviceId()`, and `void SetDefaultDevice(string deviceId)`.
- Produce an internal backend seam with active render enumeration, Multimedia-default lookup, and per-role default-setting methods; grant the test assembly internal access.
- The production backend enumerates active `DataFlow.Render` endpoints and uses Core Audio policy configuration to set Console, Multimedia, and Communications defaults. Reject missing/inactive IDs and propagate native failures.

- [ ] **Step 1: Write `AudioOutputDeviceServiceTests`** with a fake backend and tests named `GetAvailableDevices_returnsActiveRenderDevices`, `GetDefaultDeviceId_returnsMultimediaDefault`, `SetDefaultDevice_setsAllThreeDefaultRoles`, `SetDefaultDevice_doesNothingForCurrentDefault`, `SetDefaultDevice_rejectsInactiveDevice`, and `SetDefaultDevice_propagatesPolicyFailure`. Assert the exact devices/default ID, the three requested roles, no call for an already-default or inactive endpoint, and the original exception on policy failure.
- [ ] **Step 2: Run the tests and verify they fail** because the service contract does not exist.
- [ ] **Step 3: Implement the output-device model, injectable service contract, and Core Audio-backed implementation** without adding a production dependency.
- [ ] **Step 4: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj --filter FullyQualifiedName~AudioOutputDeviceServiceTests` and verify all five tests pass.**

### Task 2: Add the picker to the media flyout

**Files:**
- Modify: `FluentFlyoutWPF/ViewModels/VolumeMixerViewModel.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Modify: `FluentFlyoutWPF/Windows/VolumeMixerWindow.xaml`
- Modify: `FluentFlyoutWPF/Windows/VolumeMixerWindow.xaml.cs`
- Modify: `FluentFlyoutWPF/Resources/Localization/Dictionary-en-US.xaml`
- Modify: `FluentFlyoutWPF/Resources/Localization/Dictionary-tr.xaml`
- Create: `FluentFlyout.Tests/VolumeMixerViewModelTests.cs`

**Interfaces:**
- The view model accepts an optional `IAudioOutputDeviceService` dependency, defaulting to the production service.
- The view model exposes `ObservableCollection<AudioOutputDevice> OutputDevices`, `string? DefaultOutputDeviceId`, `void RefreshOutputDevices()`, and `void SelectOutputDevice(string deviceId)`.
- `SelectOutputDevice` calls `SetDefaultDevice`, then refreshes the current default and the existing master-volume endpoint. If setting a role fails, it refreshes actual state and rethrows so the UI can report failure.

- [ ] **Step 1: Write `VolumeMixerViewModelTests`** for `RefreshOutputDevices_loadsDevicesAndCurrentDefault`, `SelectOutputDevice_setsDefaultAndRefreshesCurrentId`, and `SelectOutputDevice_refreshesActualStateAndRethrowsWhenSwitchFails`. Assert the service calls and that the view model reflects the service's actual default after success or failure.
- [ ] **Step 2: Run the tests and verify they fail** because the injectable constructor and device-selection API do not exist yet.
- [x] **Step 3: Add the headphone/speaker button to the media flyout playback row and populate a device picker** using `TaskbarVisualizerOutputDeviceTitle` for its tooltip, endpoint-type icons, and a checked state for `DefaultOutputDeviceId`.
- [ ] **Step 4: Handle empty device lists and enumeration/selection failures** with a localized no-device message or an in-app error dialog; log failures and leave the picker reflecting the actual default.
- [ ] **Step 5: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj` and `dotnet build FluentFlyout.sln -c "GitHub Release" -p:Platform=x64`; manually verify opening the picker, selecting two active endpoints, confirming the current device is checked, and confirming volume controls follow the newly selected default.**
