# Offline Spotify Taskbar and Flyout Simplification

## Intent

Keep the media flyout useful while simplifying FluentFlyout: show Spotify only in the separate taskbar media widget, preserve the current all-player media flyout without moving its left-side content, move the output-device picker to the media flyout's upper-right area, remove four unwanted flyout features, and prevent FluentFlyout from making internet connections or transmitting app data.

## Goals

- Filter only the taskbar media widget to the native Spotify app's sessions (session application identity contains `Spotify`). Spotify Web Player sessions reported as a browser session do not count as Spotify. When no native Spotify session is available, show the widget's normal empty state. Taskbar playback buttons and active-app volume actions must target that same Spotify session. Do not change the media session selection, title, artwork, or controls in the upper-left media flyout.
- Keep the speaker/headphone output-device picker, but move its button to the media flyout's upper-right corner and make selection independent of the volume-flyout window.
- Remove the custom Volume Flyout, Taskbar Visualizer, Next Up Flyout, and Lock Keys Flyout, including their settings pages, dashboard/navigation entries, popup logic, and feature-specific hotkeys. Preserve the separate Taskbar Widget, the main Media Flyout, the output switcher, and the previously added G1/G2 macro-compatible shortcuts.
- Remove runtime outbound connections and app-triggered external web navigation, including telemetry, experiments, update checks, remote changelog loading, Store entitlement/purchase requests, and external URL launch actions. Remove the MSIX `internetClient` capability.
- Add a Windows Firewall outbound block rule for the installed per-user `FluentFlyout.exe` only. Do not change network policy for Windows, Spotify, the browser, or any other application.
- Keep existing user settings files loadable; retired setting values must not break startup or require deleting the user's configuration.
- Update the privacy documentation so it no longer claims FluentFlyout sends telemetry.

## Non-goals

- Do not filter or reposition the upper-left media flyout's player, title, artwork, or existing controls.
- Do not remove the Taskbar Widget that presents media information and playback controls; only the separate audio visualizer is removed.
- Do not disable internet access for the computer or for other applications.
- Do not block NuGet package restore, SDK downloads, or other build-time network access. The offline guarantee applies to the running FluentFlyout application, not developer tooling.
- Do not add hardware-specific G1/G2 HID support; keep their existing macro-compatible shortcut bindings.

## Approaches

1. **Remove features and network paths at their sources (chosen).** Give the taskbar widget its own Spotify-only media-session selection, decouple output-device selection from the volume window, remove the four named feature surfaces and their runtime behavior, and delete or disable every app-initiated network/browser path. Add a firewall block for the installed app as defense in depth. This preserves the requested media experience without leaving hidden features or known network paths behind.
2. **Hide or turn off the existing settings while retaining their implementation.** This is less invasive but leaves unwanted popups and network paths reachable through code, and does not satisfy "remove from the project" or "zero internet."
3. **Remove telemetry only and keep update, changelog, Store, and web-link behavior.** This preserves more conveniences, but still connects to the internet and does not meet the stated privacy requirement.

Approach 1 is recommended because the requested behavior is explicit and because hiding features or removing telemetry alone would not ensure the requested outcome. The app-specific firewall rule is a local-machine measure; the source-level removal of outbound paths is what carries with a rebuilt copy.

## Design and constraints

- Use the media session's application identity to locate the native Spotify app specifically for taskbar updates; do not infer Spotify from a browser session. Keep the existing general active-session method for the main media flyout. All taskbar title, artwork, playback state, progress, playback-button actions, and active-app volume actions must use the Spotify selection or clear/decline when it is absent.
- Place the output-device picker in the root flyout layout, aligned top-right with enough spacing to avoid the close button. Keep the playback-controls row and left-side content in their existing positions.
- The output-device picker must enumerate and switch through `AudioOutputDeviceService` directly; it must not require constructing or showing `VolumeMixerWindow`.
- Remove the custom volume popup and Ctrl+Alt+V flyout shortcut; allow the normal Windows volume OSD to remain available. Retain the existing volume view-model behavior only where the surviving Taskbar Widget uses it.
- Remove Taskbar Visualizer control/page references without removing Taskbar Widget controls hosted by `TaskbarWindow`.
- Remove Next Up and Lock Keys popup triggers, windows, settings pages, onboarding cards, and direct settings controls. Do not remove the distinct G1/G2 output shortcuts.
- Remove application HTTP requests (telemetry, experiments, update API, changelog API), Store online entitlement and purchase calls, and app UI actions that launch external websites. Update-related UI must no longer imply that an online check was performed. Windows Settings `ms-settings:` links are local system navigation, not internet links, and may remain if still relevant.
- Existing local settings should continue to deserialize. Removed feature settings may be ignored; startup must not need a settings reset.
- The app firewall rule is scoped to the installed path `C:\\Users\\Muhammed\\AppData\\Local\\Programs\\FluentFlyout-2.17.1\\FluentFlyout.exe`. It must not be a broad rule for dotnet, Windows, or the user's entire profile. If Windows refuses to create the rule without elevation, report that explicitly and keep the source-level offline changes intact.
- A Store build that no longer contacts Store services cannot perform online purchase or entitlement refresh. Existing GitHub Release builds continue to use their current local premium behavior. This loss of Store connectivity is intentional under the offline requirement.

## Validation expectations

- Tests prove that the taskbar selector accepts Spotify sessions and rejects other players while general media-flyout selection remains unchanged.
- Tests or focused XAML checks prove the output-device button is in the flyout's upper-right and not in the playback row.
- Tests prove legacy settings containing removed feature fields still load and that those features have no active popup triggers.
- Source-level verification finds no runtime `HttpClient`, `FluentFlyoutApiClient`, Store online purchase/license call, telemetry/experiments/update/changelog request, or app-launched HTTP(S) URL path.
- Build and test the WPF and test projects. Verify the firewall rule, when permitted, is limited to the exact installed executable and outbound direction.
