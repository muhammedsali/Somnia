# Output Device Switcher Design

## Intent

Add a quick way to switch Windows playback output from the media flyout, so users can move between headphones and speakers without leaving media controls or opening Windows Settings.

## Design

- Add a headphone/speaker button in the media flyout's playback-controls row, immediately after the next-track button.
- Clicking it opens a list of active playback devices. The current default output is identifiable; selecting another device makes it the Windows default for Console, Multimedia, and Communications roles.
- Keep the separate volume flyout's volume and mute controls unchanged. Handle device changes and unavailable devices without silent failure.
- Reuse the existing NAudio endpoint monitoring and endpoint-type detection. Add the Windows Core Audio policy operation needed to change the default output; do not add a package unless the existing APIs prove insufficient.

## Approaches

- **Cycle between two devices:** quick, but ambiguous with multiple headphones, HDMI, or other outputs.
- **Open a device picker (proposed):** works with any available output and makes the target explicit; adds a small transient list.

The picker is the proposed choice because a Windows machine can have more than two playback endpoints. This proposal assumes the picker should include all available playback outputs, not just devices identified as headphones or speakers.

## Scope and constraints

- No premium gating: this is part of the free GitHub build.
- Do not alter the separate taskbar media/visualizer widgets.
- Preserve existing app settings, media controls, and volume-mixer behavior.
- Reuse the existing `TaskbarVisualizerOutputDeviceTitle` localization resource for the button tooltip.
- Keep selection local to the Windows default playback route and report failures through the existing logging/UI patterns.

## G1/G2 keyboard shortcuts

The keyboard's G1/G2 keys do not have standard Windows key codes, and the connected keyboard model is unknown. Add global `Ctrl+Alt+1` and `Ctrl+Alt+2` shortcuts as a keyboard-independent fallback; users can program G1/G2 to emit those combinations using the keyboard's macro/REC feature. `Ctrl+Alt+1` selects the unique active endpoint whose name contains `Realtek(R) Audio`; `Ctrl+Alt+2` selects the unique active endpoint whose name contains `Razer Barracuda`. Windows reports both of the user's current endpoints as form factor Speakers, so endpoint-type selection would be ambiguous and could not reliably target the headset. If a target is missing or ambiguous, show an error instead of switching to an arbitrary device.

Direct vendor-specific HID handling is not viable without the exact keyboard model/protocol. A configurable key-capture UI is disproportionate for this request; the existing macro keys can emit the app shortcuts without expanding settings. The name-based target rule is specific to the user's inspected endpoints and will need adjustment if those devices are renamed or replaced.
