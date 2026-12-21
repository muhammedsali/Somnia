# Task 9 Report: Publish and Verify the Single-File Windows Executable

## Summary

Task 9 produced a reproducible `win-x64` self-contained publish configuration and a published `Somnia.exe`. The complete pre-package and final test suites passed. The GUI launch smoke checks were attempted, but UI contents and database mutations could not be observed through the available command-line session.

## Configuration

- Added `FluentFlyoutWPF/Properties/PublishProfiles/Somnia-win-x64.pubxml`.
- The profile sets:
  - `RuntimeIdentifier=win-x64`
  - `Platform=x64`
  - `SelfContained=true`
  - `PublishSingleFile=true`
  - `IncludeNativeLibrariesForSelfExtract=true`
  - `AssemblyName=Somnia`
- Changed `FluentFlyoutWPF/FluentFlyout.csproj` so the assembly/output name is `Somnia`.
- Updated `README.md` and `README.tr.md` with no-argument launch behavior, `--somnia` launch behavior, publish commands, output location, and data-path guidance.
- No launch-test edit was needed because `FluentFlyout.Tests/Somnia/SomniaLaunchRequestTests.cs` already verifies no arguments, `--somnia`, case-insensitive parsing, unknown arguments, and existing-instance signal names.

## Commands and Results

### Pre-package test

Command:

```powershell
dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64
```

Result: PASS; 100 tests passed, 0 failed, 0 skipped.

### Publish

Command:

```powershell
dotnet publish .\FluentFlyoutWPF\FluentFlyout.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishProfile=Somnia-win-x64 -p:AssemblyName=Somnia
```

Result: SUCCESS with exit code 0. The publish command reported existing nullable-reference warnings in notification, onboarding, and system-page source files, but no publish errors.

Published executable:

```text
C:\Users\Muhammed\Projeler\FluentFlyout-master\FluentFlyoutWPF\bin\Release\net10.0-windows10.0.22000.0\win-x64\publish\Somnia.exe
```

Published executable size: 233,023,098 bytes.

Additional top-level publish files and directories include `NLog.config`, `Somnia.pdb`, `Resources`, `BuildHost-net472`, and `BuildHost-netcore`. The publish output did not contain filenames matching Node, PostgreSQL, WebView, ASP.NET Core, or a separate .NET runtime package. This verifies no separately named dependencies of those kinds are present; it does not prove an executable UI trace or network behavior.

### Final regression test

Command:

```powershell
dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64
```

Result: PASS; 100 tests passed, 0 failed, 0 skipped.

## Launch and Persistence Smoke Verification

Published executable:

```text
C:\Users\Muhammed\Projeler\FluentFlyout-master\FluentFlyoutWPF\bin\Release\net10.0-windows10.0.22000.0\win-x64\publish\Somnia.exe
```

No-argument launch attempt:

- Started the published executable with no arguments.
- Process `Somnia` remained running after an 8-second observation window (PID 31404).
- The process was then stopped explicitly.
- I could observe process existence but could not visually verify tray/media behavior in this command-line session.

Direct `--somnia` launch attempt:

- Started the published executable with `--somnia` after stopping the no-argument process.
- The process exited within the 8-second observation window (PID 27332).
- I could not visually confirm that the Somnia window opened.

Existing tray-host plus `--somnia` signal attempt:

- Started the published executable with no arguments.
- Started a second published-executable process with `--somnia`.
- After a 5-second observation window, the tray process had exited and the second process remained running.
- This process-state result is consistent with the single-instance signal route, but did not visually confirm which window appeared. The UI was not observed, so this is not reported as verified visually.

Database and persistence:

- SQLite code resolves the database to `%LOCALAPPDATA%\Somnia\somnia.db`.
- The resolved path was `C:\Users\Muhammed\AppData\Local\Somnia\somnia.db`.
- The database did not exist after the launch attempts.
- Therefore note creation, transaction creation, restart persistence, and data survival through a restart could not be verified in this session.
- The published executable directory contains no `somnia.db`; source inspection and the existing database-path unit coverage establish the intended external path, but UI persistence was not observed.

## Release-Content Separation

The published executable is outside the SQLite data location:

```text
Executable: C:\Users\Muhammed\Projeler\FluentFlyout-master\FluentFlyoutWPF\bin\Release\net10.0-windows10.0.22000.0\win-x64\publish\Somnia.exe
Database: C:\Users\Muhammed\AppData\Local\Somnia\somnia.db
```

No Node, PostgreSQL, WebView, or separate .NET runtime files were found in the publish tree by filename scan.

## Fix-Loop Round 1

Reviewer finding: **Medium — Publish profile is not fully reproducible** — the profile omitted `Configuration=Release`. Although the reviewer observed that this project's `net10.0` default output is `bin\Release`, the profile is now explicit and unambiguous when invoked independently.

Change:

- Added `<Configuration>Release</Configuration>` to `FluentFlyoutWPF/Properties/PublishProfiles/Somnia-win-x64.pubxml`.

Profile-only verification command (no `-c` or other build/publish overrides):

```powershell
dotnet publish .\FluentFlyoutWPF\FluentFlyout.csproj -p:PublishProfile=Somnia-win-x64
```

Result: SUCCESS, exit code 0. Output confirms the configuration and RID paths:

```text
C:\Users\Muhammed\Projeler\FluentFlyout-master\FluentFlyoutWPF\bin\Release\net10.0-windows10.0.22000.0\win-x64\Somnia.dll
C:\Users\Muhammed\Projeler\FluentFlyout-master\FluentFlyoutWPF\bin\Release\net10.0-windows10.0.22000.0\win-x64\publish\Somnia.exe
```

The publish succeeded with the existing nullable-reference compiler warnings; no new warning category or error was observed.
