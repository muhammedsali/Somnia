# Offline Spotify Taskbar and Flyout Simplification Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Keep the upper-left media flyout intact, limit the taskbar media widget to Spotify, move output switching to the flyout's upper-right, remove four unwanted flyout features, and make the app runtime offline.

**Architecture:** Add an isolated Spotify-session selector used only by TaskbarWindow updates; retain the existing general session selection for MainWindow. Decouple output switching from VolumeMixerWindow before removing that window, then remove the requested feature UI and behavior. Delete app-originated network paths, restrict the MSIX manifest, and add an app-specific outbound firewall block for the installed EXE.

**Tech Stack:** C#, WPF/XAML, .NET 10, Windows Core Audio, Windows Firewall, xUnit.

**Spec:** [2026-12-19-offline-spotify-simplification-design.md](../specs/2026-12-19-offline-spotify-simplification-design.md)

## Global Constraints

- Filter only the taskbar media widget to the native Spotify app's sessions (session application identity contains `Spotify`). Spotify Web Player sessions reported as a browser session do not count as Spotify.
- Do not change the media session selection, title, artwork, or controls in the upper-left media flyout.
- Keep the speaker/headphone output-device picker, but move its button to the media flyout's upper-right area and make selection independent of the volume-flyout window.
- Remove the custom Volume Flyout, Taskbar Visualizer, Next Up Flyout, and Lock Keys Flyout.
- Remove runtime outbound connections and app-triggered external web navigation, including telemetry, experiments, update checks, remote changelog loading, Store entitlement/purchase requests, and external URL launch actions.
- Remove the MSIX `internetClient` capability.
- Add a Windows Firewall outbound block rule for the installed per-user `FluentFlyout.exe` only. Do not change network policy for Windows or other applications.
- Keep existing user settings files loadable; retired setting values must not break startup or require deleting the user's configuration.
- Do not block NuGet package restore, SDK downloads, or other build-time network access.
- The project targets .NET 10; if `dotnet` resolves to SDK 9, validate with a local .NET 10 SDK without changing the global PATH.

## Review Focus

- No Spotify session, or Spotify exits between notifications: clear the taskbar widget's stale metadata and progress; cover with `TaskbarMediaSessionSelectorTests.SelectSpotifySession_returnsNullWhenSpotifyIsAbsent` and a test for matching Spotify after a non-Spotify session.
- Spotify Web Player is represented as Chrome/Edge: it must not be mistaken for the Spotify desktop app; cover with `TaskbarMediaSessionSelectorTests.SelectSpotifySession_ignoresBrowserSessions`.
- A different player is active while Spotify is shown in the taskbar widget: taskbar playback and active-app volume controls must still target Spotify; verify by focused manual interaction with Spotify and another active media app.
- The output picker and close button share the flyout's upper-right area: keep both clickable and do not move the left-side media content; cover with an XAML placement test that asserts distinct top-right bounds/margins and unchanged media header hierarchy.
- Existing XML settings include removed feature values: startup must continue without retaining active popup behavior; cover with `UserSettingsCompatibilityTests.Deserialize_ignoresRemovedFlyoutSettings`.
- Firewall creation is denied or points at a different executable: do not claim outbound blocking; validate the rule's exact program path and direction and report permission errors explicitly.

---

### Task 1: Filter only the taskbar widget to Spotify

**Files:**
- Create: `FluentFlyoutWPF/Classes/TaskbarMediaSessionSelector.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Test: `FluentFlyout.Tests/TaskbarMediaSessionSelectorTests.cs`

**Interfaces:**
- Produce `TaskbarMediaSessionSelector.SelectSpotifySession<T>(IEnumerable<T> sessions, Func<T, string?> sessionIdSelector) -> T?`.
- Use `sessionIdSelector` to match only native session IDs containing `Spotify`, case-insensitively; return the first match or `null`.
- Produce taskbar-specific play/pause/previous/next and active-app volume paths that use `GetTaskbarMediaSession()`, not the general active-session selector.
- Keep `MainWindow.GetActiveMediaSession()` unchanged for the upper-left media flyout.

- [ ] **Step 1: Write failing tests** named `SelectSpotifySession_returnsSpotifyAfterOtherPlayers`, `SelectSpotifySession_returnsNullWhenSpotifyIsAbsent`, and `SelectSpotifySession_ignoresBrowserSessions`. Use the session IDs `chrome.exe`, `msedge.exe`, `Spotify.exe`, and `SpotifyAB.SpotifyMusic_123!Spotify`; assert desktop/packaged Spotify are selected and browser/other sessions are not.
- [ ] **Step 2: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj --filter FullyQualifiedName~TaskbarMediaSessionSelectorTests` and verify the tests fail because the selector does not exist.**
- [ ] **Step 3: Implement the selector and route all TaskbarWindow title, artwork, playback, and progress updates through it.** Make taskbar playback buttons and active-app volume actions target the same selected Spotify session. When it returns `null`, send the existing empty widget state and clear progress. Do not route MainWindow media-flyout updates through it.
- [ ] **Step 4: Run the focused tests and verify they pass.**

### Task 2: Move the output picker to the upper-right

**Files:**
- Modify: `FluentFlyoutWPF/MainWindow.xaml`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Modify: `FluentFlyout.Tests/MediaFlyoutOutputDevicePickerTests.cs`

**Interfaces:**
- Consume the existing `IAudioOutputDeviceService` contract and `AudioOutputDevice` model.
- The click handler enumerates devices and selects the default through `AudioOutputDeviceService`, without referencing `VolumeMixerWindow` or its view model.

- [ ] **Step 1: Update the placement regression test first** so it requires `OutputDeviceButton` at the media flyout's upper-right, outside `ControlsStackPanel`, and leaves the song-information hierarchy intact.
- [ ] **Step 2: Run the focused placement test** and verify it fails because the button is currently in the playback row.
- [ ] **Step 3: Move the button into the root flyout overlay** with spacing from the close button; switch its click handler to the existing output-device service and preserve visible error reporting.
- [ ] **Step 4: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj --filter FullyQualifiedName~MediaFlyoutOutputDevicePickerTests` and verify the new placement test passes.**

### Task 3: Remove the custom Volume Flyout

**Files:**
- Delete: `FluentFlyoutWPF/Pages/VolumeMixerPage.xaml` and `.xaml.cs`
- Delete: `FluentFlyoutWPF/Windows/VolumeMixerWindow.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Modify: `FluentFlyoutWPF/SettingsWindow.xaml`
- Modify: `FluentFlyoutWPF/Pages/HomePage.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/ViewModels/UserSettings.cs`
- Modify: related onboarding and localization resources
- Test: `FluentFlyout.Tests/FlyoutRemovalTests.cs`
- Test: `FluentFlyout.Tests/UserSettingsCompatibilityTests.cs`

**Interfaces:**
- Keep `VolumeMixerViewModel` only for surviving Taskbar Widget volume operations; do not keep or recreate the Volume Flyout window.
- Continue to use the independent output-device service introduced in Task 2.

- [ ] **Step 1: Add failing compatibility/UI tests**: `VolumeFlyout_isAbsentFromSettingsAndDashboard`, and `Deserialize_ignoresRemovedFlyoutSettings`. The compatibility test deserializes a legacy settings XML document containing `VolumeControlEnabled`, `VolumeFlyoutShortcutEnabled`, and `VolumeMixerEnabled` without throwing.
- [ ] **Step 2: Run the focused tests** and verify the removal test fails because the page is still registered and the compatibility test fails because serializing the legacy object preserves the retired XML fields.
- [ ] **Step 3: Remove the custom window/page, Ctrl+Alt+V popup behavior, volume-flyout-only settings and onboarding/dashboard links.** Keep Taskbar Widget volume adjustment via `VolumeMixerViewModel`, and allow Windows' native volume OSD to remain available.
- [ ] **Step 4: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj --filter "FullyQualifiedName~FlyoutRemovalTests|FullyQualifiedName~UserSettingsCompatibilityTests"` and verify the tests pass.**

### Task 4: Remove the Taskbar Visualizer only

**Files:**
- Delete: `FluentFlyoutWPF/Pages/TaskbarVisualizerPage.xaml` and `.xaml.cs`
- Delete: `FluentFlyoutWPF/Controls/TaskbarVisualizerControl.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/Windows/TaskbarWindow.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/ViewModels/UserSettings.cs`
- Modify: `FluentFlyoutWPF/SettingsWindow.xaml`
- Modify: `FluentFlyoutWPF/Pages/HomePage.xaml` and `.xaml.cs`
- Modify: related localization resources and unused visualizer-only assets
- Test: `FluentFlyout.Tests/FlyoutRemovalTests.cs`

**Interfaces:**
- Preserve `TaskbarWidgetControl` in `TaskbarWindow`; remove only `TaskbarVisualizerControl` and visualizer-only audio capture/state.

- [ ] **Step 1: Add failing markup tests** `TaskbarVisualizer_isAbsentWhileTaskbarWidgetRemains` and `TaskbarVisualizerPage_isAbsentFromNavigationAndDashboard`.
- [ ] **Step 2: Run the focused tests** and verify they fail against the current XAML.
- [ ] **Step 3: Remove the visualizer controls, settings, event handlers, audio capture, navigation, and now-unused assets after checking remaining references.** Preserve Taskbar Widget layout and playback behavior.
- [ ] **Step 4: Run the focused tests and verify the widget remains while the visualizer is gone.**

### Task 5: Remove Next Up and Lock Keys Flyouts

**Files:**
- Delete: `FluentFlyoutWPF/Pages/NextUpPage.xaml` and `.xaml.cs`
- Delete: `FluentFlyoutWPF/Pages/LockKeysPage.xaml` and `.xaml.cs`
- Delete: `FluentFlyoutWPF/Windows/NextUpWindow.xaml` and `.xaml.cs`
- Delete: `FluentFlyoutWPF/Windows/LockWindow.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Modify: `FluentFlyoutWPF/SettingsWindow.xaml`
- Modify: `FluentFlyoutWPF/Pages/HomePage.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/Pages/AdvancedPage.xaml`
- Modify: `FluentFlyoutWPF/ViewModels/UserSettings.cs`
- Modify: `FluentFlyoutWPF/ViewModels/OnboardingViewModel.cs`
- Modify: related localization resources and popup-only assets
- Test: `FluentFlyout.Tests/FlyoutRemovalTests.cs`
- Test: `FluentFlyout.Tests/UserSettingsCompatibilityTests.cs`

**Interfaces:**
- Preserve the low-level keyboard hook for the G1/G2-compatible output shortcuts; remove only volume-flyout and Caps/Num/Scroll/Insert popup triggers.

- [ ] **Step 1: Add failing navigation/behavior tests** `NextUpAndLockKeys_areAbsentFromSettingsAndDashboard` and legacy-settings deserialization coverage for `NextUpEnabled`, `LockKeysEnabled`, and their feature-only properties.
- [ ] **Step 2: Run the focused tests** and verify the old pages/cards are still discoverable.
- [ ] **Step 3: Remove Next Up and Lock Keys windows, triggers, settings controls/properties, onboarding entries, and resources.** Keep the G1/G2 shortcut logic intact.
- [ ] **Step 4: Run the focused tests and verify legacy settings still load and the G1/G2 code remains buildable.**

### Task 6: Remove all app-originated runtime internet paths

**Files:**
- Delete: `FluentFlyoutWPF/Classes/Clients/FluentFlyoutApiClient.cs`
- Delete: `FluentFlyoutWPF/Classes/Services/TelemetryService.cs`
- Delete: `FluentFlyoutWPF/Classes/Services/ExperimentsService.cs`
- Delete: `FluentFlyoutWPF/Classes/Services/UpdateCheckerService.cs`
- Delete: `FluentFlyoutWPF/Classes/Services/ChangelogService.cs`
- Delete: `FluentFlyoutWPF/Classes/Services/ChangelogRenderer.cs`
- Delete: `FluentFlyoutWPF/Windows/ChangelogWindow.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/App.xaml.cs`, `MainWindow.xaml.cs`, `SettingsWindow.xaml.cs`, `Pages/HomePage.xaml` and `.xaml.cs`
- Modify: `FluentFlyoutWPF/Classes/LicenseManager.cs`, `Classes/Notifications.cs`, `ViewModels/AboutViewModel.cs`
- Modify: `FluentFlyoutMSIX/Package.appxmanifest`
- Modify: `PRIVACY-POLICY.md`
- Test: `FluentFlyout.Tests/OfflineRuntimeBoundaryTests.cs`

**Interfaces:**
- No runtime HTTP client, StoreContext online license/purchase flow, or app-launched HTTP(S) URL remains.
- GitHub Release local premium behavior remains; online Store purchase and entitlement refresh are unavailable by design.
- Keep local OS navigation such as `ms-settings:` where relevant.

- [ ] **Step 1: Add failing boundary tests** `MsixManifest_doesNotRequestInternetClient` and `UpdateAndChangelogNavigation_isAbsentFromHomeAndSettings`. Parse the actual manifest and XAML and assert the capability and online UI affordances are absent.
- [ ] **Step 2: Run the focused boundary tests** and verify they fail against current files.
- [ ] **Step 3: Remove telemetry, experiments, update/changelog requests and UI, Store license/purchase network calls, and all app-triggered external website launches.** Preserve unrelated local notifications and local settings.
- [ ] **Step 4: Update the privacy policy** to state that the app itself does not send telemetry or make runtime internet requests, while distinguishing operating-system or Store diagnostics outside the app.
- [ ] **Step 5: Run the focused tests and perform a source audit** for `HttpClient`, `FluentFlyoutApiClient`, `StoreContext`, `TelemetryService`, `ExperimentsService`, `UpdateCheckerService`, `ChangelogService`, and app-launched HTTP(S) URLs. No runtime network path should remain.

### Task 7: Validate, firewall-block, and relaunch the offline build

**Files:**
- No source files; operate only on the exact per-user install at `%LOCALAPPDATA%\Programs\FluentFlyout-2.17.1`.

**Interfaces:**
- Firewall rule: outbound block for the exact installed `FluentFlyout.exe` path only, using display name `FluentFlyout Offline - block outbound`.

- [ ] **Step 1: Run `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj` and verify the full suite passes.**
- [ ] **Step 2: Run `dotnet build FluentFlyoutWPF\FluentFlyout.csproj -c "GitHub Release" -p:Platform=x64` and verify it succeeds.**
- [ ] **Step 3: Create or verify the exact-path outbound Windows Firewall block rule.** If Windows refuses due to elevation, stop and report that the app source is offline but OS-level blocking could not be installed; do not create a broader rule.
- [ ] **Step 4: Copy the successful Release output to the per-user install, stop only its own running process, launch it, and verify it remains responsive.**
- [ ] **Step 5: Verify the firewall rule's program path and outbound direction, and re-run the runtime-network source audit.**
