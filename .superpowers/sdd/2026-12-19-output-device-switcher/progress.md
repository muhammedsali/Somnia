# SDD ledger — plan file docs/superpowers/plans/2026-12-19-output-device-switcher.md

Pre-flight: Task 1 produces IAudioOutputDeviceService and AudioOutputDevice; Task 2 consumes both in VolumeMixerViewModel. The plan's interfaces align.

Ruling: Work in the provided project directory — it is not a Git checkout, so no branch/worktree exists to isolate; the user explicitly requested a feature addition here. Cost if wrong: edits affect the only local project copy without Git rollback.

Task 1: complete (no Git commit available; 6 service tests pass).

Task 2: complete (picker is in the media flyout playback-controls row, not the separate volume flyout; localized empty-device message, visible/logged switch errors, and current-default check mark are implemented).

Verification:
- `dotnet test FluentFlyout.Tests\FluentFlyout.Tests.csproj` → 10 passed, 0 failed.
- `dotnet build FluentFlyoutWPF\FluentFlyout.csproj -c "GitHub Release" -p:Platform=x64` → succeeded with pre-existing warnings.
- The Release build was copied to `%LOCALAPPDATA%\Programs\FluentFlyout-2.17.1`; its assembly hash matches the build output and the relaunched process reports responsive.
- The media-flyout placement regression test was added and verified red before the control was moved.
- `dotnet build FluentFlyout.sln -c "GitHub Release" -p:Platform=x64` → blocked by missing Visual Studio Desktop Bridge (`Microsoft.DesktopBridge.props`) required by the MSIX packaging project. The WPF application itself builds successfully.
- Did not switch the user's real audio output device during verification.
