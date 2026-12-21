# Somnia Native Desktop Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Deliver Somnia as a native, offline-first WPF desktop experience with persistent local SQLite data, while preserving FluentFlyout's current media, taskbar, settings, and tray behavior.

**Architecture:** Keep the existing hidden media `MainWindow` and settings window intact, and add a separate `SomniaWindow` with native module navigation. Use EF Core SQLite behind asynchronous module services, store the database under the current Windows user's LocalAppData, and publish the app as a self-contained single-file Windows executable.

**Tech Stack:** .NET 10 WPF, WPF-UI, MicaWPF, CommunityToolkit.Mvvm, EF Core 10 SQLite, xUnit, SQLite.

**Spec:** `docs/superpowers/specs/2026-12-21-somnia-native-desktop-design.md`

## Global Constraints

- Keep the existing `FluentFlyoutWPF/MainWindow.xaml` media flyout, taskbar widget, settings window, configurable tray click, and default single-instance route working.
- Somnia screens are native WPF; do not add WebView, Next.js, Node.js, a local HTTP server, PostgreSQL, or network dependencies.
- Use EF Core SQLite and store persistent data at `%LocalAppData%\Somnia\somnia.db`, outside the executable.
- Seed the catalog with 14 current catalog definitions, five installed modules (notes, finance, water, tasks, calendar), and an eight-slot Orbit limit. Do not seed demo notes, tasks, transactions, water logs, or personal credentials.
- Do not add login, Google OAuth, subscriptions, payments, or cloud sync.
- Calendar V1 supports one-time, daily, and weekly events; edits affect the complete recurring series. Per-occurrence exceptions and monthly recurrence are deferred.
- Water goals are date-specific; streaks use consecutive local dates meeting each date's goal. An incomplete current day does not end the streak until the day ends.
- Local backup/restore is in scope. Validate backups and create a safety copy before restore; never transmit personal data.
- Migration and restore errors must preserve existing data and be shown to the user; never fall back silently to sample data.
- Publish `win-x64` as a self-contained single-file executable first. Keep the SQLite database separate so upgrades do not replace user data.
- Migrate user-facing branding to Somnia without a broad namespace or solution rename in the first release. Retain all existing license and copyright notices.
- Add user-visible text through the existing localization resource system and keep all 29 supported language dictionaries consistent.

## Review Focus

- **Existing vs. second-instance launch:** no argument must retain the current behavior, while `--somnia` opens only the Somnia window in the already-running process. Pin this in `SomniaLaunchRequestTests`.
- **First run vs. restart:** a new database must seed only the module catalog and five installed modules; user data must survive reopening. Pin this in `SomniaDatabaseInitializerTests`.
- **Database migration failure:** an invalid or unsupported database must remain recoverable and must not be overwritten or silently seeded. Pin this in `SomniaDatabaseInitializerTests`.
- **Backup validation and restore failure:** reject invalid/wrong-version backups without replacing the live database; preserve a safety copy. Pin this in `SomniaBackupServiceTests`.
- **Local date boundaries and recurrence boundaries:** goal changes must not rewrite earlier water targets, and daily/weekly occurrences must respect their end date and selected weekdays. Pin these in `WaterServiceTests` and `CalendarServiceTests`.

---

This is one cohesive application plan: the modules share the Somnia shell,
database, and release contract. Each module task below has its own focused tests
and can be reviewed as a separately testable delivery.

## Preflight

Before changing product code, run the existing baseline and keep any pre-existing
failure separate from regressions introduced by Somnia.

Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

Run: `dotnet build .\FluentFlyoutWPF\FluentFlyout.csproj -c Debug -p:Platform=x64`

Expected: record the actual baseline result; do not assume or conceal existing
failures.

## Planned File Structure

- `FluentFlyoutWPF/Somnia/Launch/SomniaLaunchRequest.cs` — parse the `--somnia` argument without changing the existing default launch route.
- `FluentFlyoutWPF/Somnia/Contracts/SomniaPageKey.cs` — stable identifiers for native Somnia pages.
- `FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml` and `.xaml.cs` — separate native main window and module navigation.
- `FluentFlyoutWPF/Somnia/ViewModels/SomniaShellViewModel.cs` — selected page and navigation state for Somnia.
- `FluentFlyoutWPF/Somnia/Data/Entities/*.cs` — SQLite entities for catalog state, notes, finance, water, tasks, calendar, and Somnia preferences.
- `FluentFlyoutWPF/Somnia/Data/SomniaDbContext.cs` — EF Core entity sets, keys, indexes, constraints, and relationships.
- `FluentFlyoutWPF/Somnia/Data/SomniaDatabase.cs` — database path and context-factory creation.
- `FluentFlyoutWPF/Somnia/Data/SomniaDatabaseInitializer.cs` — startup migration and built-in metadata initialization when Somnia opens.
- `FluentFlyoutWPF/Somnia/Data/SomniaDesignTimeDbContextFactory.cs` — EF CLI design-time context creation.
- `FluentFlyoutWPF/Somnia/Data/SomniaDefaults.cs` — eight Orbit slots, 2,500 ml default water goal, and non-personal defaults.
- `FluentFlyoutWPF/Somnia/SomniaRuntime.cs` — compose and own the data factory and module services; initialize only when Somnia opens.
- `FluentFlyoutWPF/Somnia/Data/Migrations/*.cs` — versioned EF Core schema migrations.
- `FluentFlyoutWPF/Somnia/Data/SomniaBackupService.cs` — migration safety copy and user-requested backup/restore.
- `FluentFlyoutWPF/Somnia/Services/*.cs` — module-specific query, write, and calculation behavior.
- `FluentFlyoutWPF/Somnia/ViewModels/*.cs` — module presentation state and commands; no database logic in views.
- `FluentFlyoutWPF/Somnia/Views/Pages/*.xaml` and `.xaml.cs` — Orbit, catalog, notes, finance, water, tasks, calendar, and local-data screens.
- `FluentFlyoutWPF/MainWindow.xaml` and `.xaml.cs` — add a dedicated tray command and forward `--somnia` requests; preserve the existing media/tray settings path.
- `FluentFlyoutWPF/Resources/Localization/Dictionary-*.xaml` — localized Somnia navigation and module strings in all supported dictionaries.
- `FluentFlyoutWPF/FluentFlyout.csproj` — EF Core dependency and final executable identity/publish configuration.
- `FluentFlyout.Tests/FluentFlyout.Tests.csproj` — SQLite test provider dependency.
- `FluentFlyout.Tests/Somnia/*Tests.cs` — launch, database, module, backup, and localization regression tests.
- `FluentFlyoutWPF/Properties/PublishProfiles/Somnia-win-x64.pubxml` — reproducible self-contained single-file publish profile.
- `README.md` and `README.tr.md` — Somnia launch, offline-data, backup, and executable instructions.

## Task 1: Add a separate Somnia window and launch route

**Files:**
- Create: `FluentFlyoutWPF/Somnia/Launch/SomniaLaunchRequest.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/SomniaPageKey.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/SomniaShellViewModel.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml`
- Modify: `FluentFlyoutWPF/MainWindow.xaml.cs`
- Modify: `FluentFlyoutWPF/Resources/Localization/Dictionary-*.xaml`
- Test: `FluentFlyout.Tests/Somnia/SomniaLaunchRequestTests.cs`

**Interfaces:**
- Produces: `SomniaLaunchRequest.Parse(IReadOnlyList<string> args) -> SomniaLaunchDestination`, where the destination is `ExistingDefault` or `SomniaHome`.
- Produces: `SomniaLaunchRequest.GetExistingInstanceSignalName(SomniaLaunchDestination destination) -> string`, returning `FluentFlyout_OpenSettings` for `ExistingDefault` and `FluentFlyout_OpenSomnia` for `SomniaHome`.
- Produces: `SomniaWindow.ShowInstance() -> void`, which activates or creates one Somnia window on the WPF dispatcher.
- Produces: `SomniaShellViewModel.NavigateTo(SomniaPageKey page) -> void`.
- Consumes: current `SettingsWindow.ShowInstance()`, existing single-instance signaling, WPF-UI navigation, Mica resources, and `CommunityToolkit.Mvvm`.

- [ ] **Step 1: Write failing launch-routing tests**

  Add `Parse_NoArguments_UsesExistingDefaultRoute`, `Parse_SomniaArgument_RequestsSomniaHome`, and `Parse_UnknownArguments_UsesExistingDefaultRoute`. Assert that matching `--somnia` is case-insensitive and unrelated arguments do not change the default. Also add `GetExistingInstanceSignalName_DefaultRoute_UsesSettingsSignal` and `GetExistingInstanceSignalName_SomniaHome_UsesSomniaSignal` so second-instance dispatch cannot regress to opening Settings for both requests.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter FullyQualifiedName~SomniaLaunchRequestTests`

  Expected: FAIL because `SomniaLaunchRequest` and `SomniaLaunchDestination` do not exist.

- [ ] **Step 3: Implement launch parsing, window shell, and entry points**

  Implement the parser and signal-name mapping, and a separate Mica-backed Somnia window with native navigation. Add an “Open Somnia” tray item without changing the existing settings item or configurable tray left-click. On first launch with `--somnia`, show Somnia after the media/tray host has initialized and hidden. A second process must signal the existing process using the route-specific signal; the existing process listens for both routes and opens Somnia or Settings accordingly. Closing Somnia must not close the media/tray host.

- [ ] **Step 4: Run focused and compatibility tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter "FullyQualifiedName~SomniaLaunchRequestTests|FullyQualifiedName~OfflineRuntimeBoundaryTests"`

  Expected: PASS; existing offline and tray-related behavior remains intact.

- [ ] **Step 5: Commit the shell**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Launch/SomniaLaunchRequest.cs FluentFlyoutWPF/Somnia/Contracts/SomniaPageKey.cs FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml.cs FluentFlyoutWPF/Somnia/ViewModels/SomniaShellViewModel.cs FluentFlyoutWPF/MainWindow.xaml FluentFlyoutWPF/MainWindow.xaml.cs FluentFlyoutWPF/Resources/Localization FluentFlyout.Tests/Somnia/SomniaLaunchRequestTests.cs
  git commit -m "feat: add native Somnia window" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 2: Create the SQLite data foundation

**Files:**
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/OrbitModuleEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/NoteFolderEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/NoteEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/NoteChecklistItemEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/BudgetCategoryEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/FinanceTransactionEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/WaterDayGoalEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/WaterIntakeEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/SomniaTaskEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/CalendarEventEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Entities/SomniaPreferenceEntity.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaDbContext.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaDatabase.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaDatabaseInitializer.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaDesignTimeDbContextFactory.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaDefaults.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaModuleCatalog.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/SomniaBackupService.cs`
- Create: `FluentFlyoutWPF/Somnia/SomniaRuntime.cs`
- Modify: `FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Migrations/*.cs`
- Modify: `FluentFlyoutWPF/FluentFlyout.csproj`
- Modify: `FluentFlyoutWPF/Resources/Localization/Dictionary-*.xaml`
- Modify: `FluentFlyout.Tests/FluentFlyout.Tests.csproj`
- Create: `.config/dotnet-tools.json`
- Test: `FluentFlyout.Tests/Somnia/SomniaDatabaseInitializerTests.cs`
- Test: `FluentFlyout.Tests/Somnia/SomniaStartupLocalizationTests.cs`

**Interfaces:**
- Produces: `SomniaDatabase.GetDatabasePath(string localAppDataPath) -> string`.
- Produces: `SomniaDatabase.CreateFactory(string databasePath) -> IDbContextFactory<SomniaDbContext>`.
- Produces: `SomniaDatabaseInitializer.InitializeAsync(CancellationToken cancellationToken = default) -> Task`.
- Produces: `SomniaDefaults.MaxOrbitSlots == 8`, `SomniaDefaults.InitialWaterTargetMl == 2500`, and `SomniaModuleCatalog.CreateDefaults() -> IReadOnlyList<OrbitModuleEntity>`.
- Produces: `SomniaBackupService.CreateSafetyCopyAsync(CancellationToken cancellationToken = default) -> Task<string>` for migrations.
- Produces: `SomniaRuntime.CreateAsync(CancellationToken cancellationToken = default) -> Task<SomniaRuntime>`, initializing the database and exposing the shared data factory. Add service properties to this runtime in the module tasks as those services are introduced; do not use placeholder services.
- Consumes: the approved entity mapping and the Somnia launch lifecycle from Task 1.

- [ ] **Step 1: Write failing path, seed, persistence, and migration-safety tests**

  Add `GetDatabasePath_UsesSomniaFolderUnderLocalAppData`, `InitializeAsync_FirstRunSeedsFourteenModulesAndFiveInstalled`, `InitializeAsync_SeedsDefaultBudgetCategoriesWithoutUserLimits`, `InitializeAsync_DoesNotSeedDemoPersonalRecords`, `Data_SurvivesNewContextAndProcessLikeRestart`, and `InitializeAsync_MigrationFailurePreservesDatabaseAndReportsError`. In `SomniaStartupLocalizationTests`, add `AllDictionariesContainDatabaseFailureMessage` for the startup error resource.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter FullyQualifiedName~SomniaDatabaseInitializerTests`

  Expected: FAIL because the Somnia database, entities, and initializer do not exist.

- [ ] **Step 3: Implement entities, context, versioned migrations, and initializer**

  Add `Microsoft.EntityFrameworkCore.Sqlite` 10.0.0 to the WPF and test projects; add `Microsoft.EntityFrameworkCore.Design`, an `IDesignTimeDbContextFactory<SomniaDbContext>`, and a local `dotnet-ef` 10.0.0 tool manifest for migrations. Use decimal amounts for finance, typed date/time fields for daily records and recurrence, and normalized note checklist rows. Seed 14 catalog definitions with five initially installed and the four non-personal budget category labels without example limits. Use a 2,500 ml default water target when no goal history exists; do not seed intake logs or personal sample records. Create the database under `%LocalAppData%\\Somnia\\somnia.db`. Run initialization only when Somnia opens, back up an existing database before migrating, and stop Somnia startup without replacing data or falling back to demo values. On initialization failure, log the full exception, display the localized `SomniaDatabaseInitializationFailed` resource from all 29 language dictionaries, and keep the media/tray host running.

- [ ] **Step 4: Generate the initial EF migration**

  Run: `dotnet tool restore`

  Run: `dotnet ef migrations add SomniaInitial --project .\FluentFlyoutWPF\FluentFlyout.csproj --startup-project .\FluentFlyoutWPF\FluentFlyout.csproj --output-dir Somnia\Data\Migrations`

  Expected: the initial migration and model snapshot are generated under `FluentFlyoutWPF/Somnia/Data/Migrations`.

- [ ] **Step 5: Run database tests and full existing unit tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Expected: PASS, including a reopen test that reads persisted rows from a new context and a migration-failure test that confirms the original database remains readable.

- [ ] **Step 6: Commit the storage foundation**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Data FluentFlyoutWPF/Somnia/SomniaRuntime.cs FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml.cs FluentFlyoutWPF/FluentFlyout.csproj FluentFlyoutWPF/Resources/Localization FluentFlyout.Tests/FluentFlyout.Tests.csproj FluentFlyout.Tests/Somnia/SomniaDatabaseInitializerTests.cs FluentFlyout.Tests/Somnia/SomniaStartupLocalizationTests.cs .config/dotnet-tools.json
  git commit -m "feat: add Somnia SQLite storage" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 3: Implement Orbit and module catalog persistence

**Files:**
- Create: `FluentFlyoutWPF/Somnia/Services/OrbitService.cs`
- Modify: `FluentFlyoutWPF/Somnia/SomniaRuntime.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/OrbitOverview.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/OrbitViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/ModuleCatalogViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/OrbitPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/OrbitPage.xaml.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/ModuleCatalogPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/ModuleCatalogPage.xaml.cs`
- Test: `FluentFlyout.Tests/Somnia/OrbitServiceTests.cs`

**Interfaces:**
- Produces: `OrbitService.GetOrbitAsync(CancellationToken cancellationToken = default) -> Task<OrbitOverview>`.
- Produces: `OrbitService.SetInstalledAsync(string moduleId, bool installed, CancellationToken cancellationToken = default) -> Task`.
- Produces: `OrbitOverview` with `MaxSlots`, `UsedSlots`, and ordered installed module summaries; no account or credential fields.
- Consumes: `IDbContextFactory<SomniaDbContext>`, `SomniaModuleCatalog`, and `SomniaDefaults.MaxOrbitSlots` from Task 2.

- [ ] **Step 1: Write failing Orbit behavior tests**

  Add `GetOrbitAsync_ReturnsInstalledModulesInSlotOrder`, `SetInstalledAsync_PersistsAcrossContexts`, `SetInstalledAsync_AssignsFirstAvailableSlot`, and `SetInstalledAsync_RejectsInstallWhenEightSlotsAreFull`.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter FullyQualifiedName~OrbitServiceTests`

  Expected: FAIL because `OrbitService` and its result contract do not exist.

- [ ] **Step 3: Implement Orbit service, view model, and native pages**

  Persist module installation and slot order through the shared context. Enforce the eight-slot maximum inside the service, not only in the UI. Register `OrbitService` in `SomniaRuntime`. Show the five installed modules by default and keep unimplemented catalog cards unavailable or clearly inactive; never imply that an unavailable module is functional.

- [ ] **Step 4: Run Orbit and database tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter "FullyQualifiedName~OrbitServiceTests|FullyQualifiedName~SomniaDatabaseInitializerTests"`

  Expected: PASS; installation changes survive reopening the database.

- [ ] **Step 5: Commit Orbit and catalog**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Services/OrbitService.cs FluentFlyoutWPF/Somnia/SomniaRuntime.cs FluentFlyoutWPF/Somnia/Contracts/OrbitOverview.cs FluentFlyoutWPF/Somnia/ViewModels/OrbitViewModel.cs FluentFlyoutWPF/Somnia/ViewModels/ModuleCatalogViewModel.cs FluentFlyoutWPF/Somnia/Views/Pages/OrbitPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/OrbitPage.xaml.cs FluentFlyoutWPF/Somnia/Views/Pages/ModuleCatalogPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/ModuleCatalogPage.xaml.cs FluentFlyout.Tests/Somnia/OrbitServiceTests.cs
  git commit -m "feat: add persistent Orbit catalog" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 4: Implement native notes and checklists

**Files:**
- Create: `FluentFlyoutWPF/Somnia/Services/NotesService.cs`
- Modify: `FluentFlyoutWPF/Somnia/SomniaRuntime.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/NoteDraft.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/NoteFolderDraft.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/NoteMetadataUpdate.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/NotesWorkspace.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/NotesViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/NotesPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/NotesPage.xaml.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Dialogs/NoteEditorDialog.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Dialogs/NoteEditorDialog.xaml.cs`
- Test: `FluentFlyout.Tests/Somnia/NotesServiceTests.cs`

**Interfaces:**
- Produces: `NotesService.GetWorkspaceAsync(CancellationToken cancellationToken = default) -> Task<NotesWorkspace>`.
- Produces: `NotesService.CreateFolderAsync(NoteFolderDraft draft, CancellationToken cancellationToken = default) -> Task<Guid>`.
- Produces: `NotesService.CreateNoteAsync(NoteDraft draft, CancellationToken cancellationToken = default) -> Task<Guid>`.
- Produces: `NotesService.UpdateNoteAsync(Guid noteId, NoteDraft draft, CancellationToken cancellationToken = default) -> Task`.
- Produces: `NotesService.UpdateMetadataAsync(Guid noteId, NoteMetadataUpdate update, CancellationToken cancellationToken = default) -> Task`.
- Produces: `NotesService.DeleteNoteAsync(Guid noteId, CancellationToken cancellationToken = default) -> Task`.
- Consumes: normalized note/folder/checklist entities and `IDbContextFactory<SomniaDbContext>` from Task 2.

- [ ] **Step 1: Write failing notes persistence tests**

  Add `GetWorkspaceAsync_CreatesNeutralGeneralFolderWhenNoFoldersExist`, `CreateFolderAsync_PersistsFolderAfterReopen`, `CreateNoteAsync_PersistsTextNoteAndFolder`, `CreateNoteAsync_PersistsOrderedChecklistRows`, `UpdateMetadataAsync_PersistsPinColorAndArchive`, `UpdateNoteAsync_ChangesContentAfterReopen`, and `DeleteNoteAsync_RemovesNoteAndChecklistRows`.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter FullyQualifiedName~NotesServiceTests`

  Expected: FAIL because the notes service and contracts do not exist.

- [ ] **Step 3: Implement notes service and native notes workspace**

  Persist folders, text/checklist notes, checklist ordering and checked state, tags, colors, pin/archive state, and create/edit/delete actions. Register `NotesService` in `SomniaRuntime`. Provide Keep-like grid, list, and table views. When no folders exist, create a neutral `Genel` folder on first use rather than importing sample folders or notes.

- [ ] **Step 4: Run notes and database tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter "FullyQualifiedName~NotesServiceTests|FullyQualifiedName~SomniaDatabaseInitializerTests"`

  Expected: PASS; note edits and checklist state remain after creating a new context.

- [ ] **Step 5: Commit notes**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Services/NotesService.cs FluentFlyoutWPF/Somnia/SomniaRuntime.cs FluentFlyoutWPF/Somnia/Contracts/NoteDraft.cs FluentFlyoutWPF/Somnia/Contracts/NoteFolderDraft.cs FluentFlyoutWPF/Somnia/Contracts/NotesWorkspace.cs FluentFlyoutWPF/Somnia/Contracts/NoteMetadataUpdate.cs FluentFlyoutWPF/Somnia/ViewModels/NotesViewModel.cs FluentFlyoutWPF/Somnia/Views/Pages/NotesPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/NotesPage.xaml.cs FluentFlyoutWPF/Somnia/Views/Dialogs/NoteEditorDialog.xaml FluentFlyoutWPF/Somnia/Views/Dialogs/NoteEditorDialog.xaml.cs FluentFlyout.Tests/Somnia/NotesServiceTests.cs
  git commit -m "feat: add persistent native notes" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 5: Implement tasks and recurring calendar events

**Files:**
- Create: `FluentFlyoutWPF/Somnia/Services/TasksService.cs`
- Create: `FluentFlyoutWPF/Somnia/Services/CalendarService.cs`
- Modify: `FluentFlyoutWPF/Somnia/SomniaRuntime.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/TaskDraft.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/TaskFilter.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/CalendarEventDraft.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/CalendarOccurrence.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/TasksViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/CalendarViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/TasksPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/TasksPage.xaml.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/CalendarPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/CalendarPage.xaml.cs`
- Modify: `FluentFlyoutWPF/Somnia/Data/Entities/CalendarEventEntity.cs`
- Modify: `FluentFlyoutWPF/Somnia/Data/SomniaDbContext.cs`
- Create: `FluentFlyoutWPF/Somnia/Data/Migrations/*CalendarRecurrence*.cs`
- Test: `FluentFlyout.Tests/Somnia/TasksServiceTests.cs`
- Test: `FluentFlyout.Tests/Somnia/CalendarServiceTests.cs`

**Interfaces:**
- Produces: `TasksService.GetTasksAsync(TaskFilter filter, CancellationToken cancellationToken = default) -> Task<IReadOnlyList<SomniaTaskEntity>>`.
- Produces: `TaskFilter` values `All`, `Pending`, and `Completed`.
- Produces: `TasksService.CreateAsync(TaskDraft draft, CancellationToken cancellationToken = default) -> Task<Guid>`.
- Produces: `TasksService.SetCompletedAsync(Guid taskId, bool completed, CancellationToken cancellationToken = default) -> Task`.
- Produces: `CalendarService.GetOccurrencesAsync(DateOnly from, DateOnly through, CancellationToken cancellationToken = default) -> Task<IReadOnlyList<CalendarOccurrence>>`.
- Produces: `CalendarService.CreateAsync(CalendarEventDraft draft, CancellationToken cancellationToken = default) -> Task<Guid>`.
- Produces: `CalendarService.UpdateAsync(Guid eventId, CalendarEventDraft draft, CancellationToken cancellationToken = default) -> Task`.
- Produces: `CalendarEventDraft` with title, start date/time, duration, type, location, frequency (`None`, `Daily`, `Weekly`), interval, selected weekdays, and optional end date.
- Consumes: the shared SQLite factory and entity conventions from Task 2.

- [ ] **Step 1: Write failing task and calendar behavior tests**

  Add `TasksServiceTests.CreateAndToggleTask_PersistsAfterReopen`, `GetTasksAsync_FiltersPendingAndCompleted`, `GetTasksAsync_OrdersTopPrioritiesFirst`, and calendar tests `CreateAsync_PersistsOneTimeEvent`, `GetOccurrencesAsync_ExpandsDailyAndWeeklyRules`, `GetOccurrencesAsync_RespectsWeekdaysAndEndDate`, and `UpdateSeries_ChangesAllOccurrences`.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter "FullyQualifiedName~TasksServiceTests|FullyQualifiedName~CalendarServiceTests"`

  Expected: FAIL because the services, recurrence fields, and occurrence contract do not exist.

- [ ] **Step 3: Implement task persistence and recurrence calculation**

  Store task title, category, priority, top-priority state, due date, completion state, and timestamps. Store calendar dates and times as typed values, with recurrence frequency (`None`, `Daily`, `Weekly`), interval, selected weekdays, and optional end date. Register both services in `SomniaRuntime`. Generate occurrences for the requested local date range; V1 edits update the whole series and does not create per-occurrence exceptions.

- [ ] **Step 4: Implement native task and calendar pages**

  Add task create/filter/complete/top-priority flows and a native calendar timeline for meetings, focus blocks, and routines. Do not use the sample time labels as persisted values.

- [ ] **Step 5: Run focused and complete tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Expected: PASS, including weekly weekday selection and recurrence end-date tests.

- [ ] **Step 6: Commit tasks and calendar**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Services/TasksService.cs FluentFlyoutWPF/Somnia/Services/CalendarService.cs FluentFlyoutWPF/Somnia/SomniaRuntime.cs FluentFlyoutWPF/Somnia/Contracts/TaskDraft.cs FluentFlyoutWPF/Somnia/Contracts/TaskFilter.cs FluentFlyoutWPF/Somnia/Contracts/CalendarEventDraft.cs FluentFlyoutWPF/Somnia/Contracts/CalendarOccurrence.cs FluentFlyoutWPF/Somnia/ViewModels/TasksViewModel.cs FluentFlyoutWPF/Somnia/ViewModels/CalendarViewModel.cs FluentFlyoutWPF/Somnia/Views/Pages/TasksPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/TasksPage.xaml.cs FluentFlyoutWPF/Somnia/Views/Pages/CalendarPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/CalendarPage.xaml.cs FluentFlyoutWPF/Somnia/Data FluentFlyout.Tests/Somnia/TasksServiceTests.cs FluentFlyout.Tests/Somnia/CalendarServiceTests.cs
  git commit -m "feat: add tasks and recurring calendar" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 6: Implement finance and water tracking

**Files:**
- Create: `FluentFlyoutWPF/Somnia/Services/FinanceService.cs`
- Create: `FluentFlyoutWPF/Somnia/Services/WaterService.cs`
- Modify: `FluentFlyoutWPF/Somnia/SomniaRuntime.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/FinanceTransactionDraft.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/FinanceOverview.cs`
- Create: `FluentFlyoutWPF/Somnia/Contracts/WaterOverview.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/FinanceViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/WaterViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/FinancePage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/FinancePage.xaml.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/WaterPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/WaterPage.xaml.cs`
- Modify: `FluentFlyoutWPF/Somnia/Data/SomniaDbContext.cs`
- Test: `FluentFlyout.Tests/Somnia/FinanceServiceTests.cs`
- Test: `FluentFlyout.Tests/Somnia/WaterServiceTests.cs`

**Interfaces:**
- Produces: `FinanceService.GetOverviewAsync(int year, int month, CancellationToken cancellationToken = default) -> Task<FinanceOverview>`.
- Produces: `FinanceService.AddTransactionAsync(FinanceTransactionDraft draft, CancellationToken cancellationToken = default) -> Task<Guid>`.
- Produces: `FinanceService.SetBudgetLimitAsync(Guid categoryId, decimal limit, CancellationToken cancellationToken = default) -> Task`.
- Produces: `WaterService.GetOverviewAsync(DateOnly date, CancellationToken cancellationToken = default) -> Task<WaterOverview>`.
- Produces: `WaterService.AddIntakeAsync(int amountMl, string label, DateTimeOffset occurredAt, CancellationToken cancellationToken = default) -> Task<Guid>`.
- Produces: `WaterService.SetDailyGoalAsync(DateOnly effectiveDate, int targetMl, CancellationToken cancellationToken = default) -> Task`.
- Consumes: finance, water, goal, and category entities from Task 2.

- [ ] **Step 1: Write failing finance and hydration tests**

  Add `FinanceServiceTests.AddTransactionAsync_UsesDecimalAndPersists`, `AddTransactionAsync_RejectsNonPositiveAmount`, `GetOverviewAsync_DerivesIncomeExpenseAndBalanceForRequestedMonth`, `SetBudgetLimitAsync_PersistsCategoryLimit`; and `WaterServiceTests.AddIntakeAsync_PersistsTimestampAndAmount`, `GetOverviewAsync_UsesGoalForRequestedDate`, `GetOverviewAsync_InheritsPreviousGoalForNewDate`, `GetOverviewAsync_StreakUsesConsecutiveLocalDates`, `SetDailyGoalAsync_DoesNotRewritePreviousDates`, `SetDailyGoalAsync_RejectsNonPositiveTarget`, and `GetOverviewAsync_HandlesDaylightSavingBoundary`.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter "FullyQualifiedName~FinanceServiceTests|FullyQualifiedName~WaterServiceTests"`

  Expected: FAIL because the module services and overview contracts do not exist.

- [ ] **Step 3: Implement finance persistence and derived summaries**

  Persist transactions with decimal amounts and real dates. Use the four built-in category labels seeded in Task 2 without user limits; calculate income, expense, balance, and category totals from stored records. Do not persist formatted totals as separate mutable values or copy example budget values.

- [ ] **Step 4: Implement water goals, intake history, and streaks**

  Persist each intake and a date-specific goal. When a date has no explicit goal, inherit the most recent prior goal or use `SomniaDefaults.InitialWaterTargetMl`. Calculate daily progress from that date's entries. Count consecutive local dates that met their saved goal; an incomplete current day remains pending until the local day ends.

  Register `FinanceService` and `WaterService` in `SomniaRuntime`.

- [ ] **Step 5: Implement native finance and water pages**

  Add transaction creation/history, editable category budgets, quick water-intake actions, target editing, daily progress, and history. Add tests `AddTransactionAsync_RejectsNonPositiveAmount` and `SetDailyGoalAsync_RejectsNonPositiveTarget`; reject non-positive amounts and invalid targets before writing to SQLite.

- [ ] **Step 6: Run focused and complete tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Expected: PASS, including decimal calculation, target-history, local-date, and restart persistence cases.

- [ ] **Step 7: Commit finance and water**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Services/FinanceService.cs FluentFlyoutWPF/Somnia/Services/WaterService.cs FluentFlyoutWPF/Somnia/SomniaRuntime.cs FluentFlyoutWPF/Somnia/Contracts/FinanceTransactionDraft.cs FluentFlyoutWPF/Somnia/Contracts/FinanceOverview.cs FluentFlyoutWPF/Somnia/Contracts/WaterOverview.cs FluentFlyoutWPF/Somnia/ViewModels/FinanceViewModel.cs FluentFlyoutWPF/Somnia/ViewModels/WaterViewModel.cs FluentFlyoutWPF/Somnia/Views/Pages/FinancePage.xaml FluentFlyoutWPF/Somnia/Views/Pages/FinancePage.xaml.cs FluentFlyoutWPF/Somnia/Views/Pages/WaterPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/WaterPage.xaml.cs FluentFlyoutWPF/Somnia/Data FluentFlyout.Tests/Somnia/FinanceServiceTests.cs FluentFlyout.Tests/Somnia/WaterServiceTests.cs
  git commit -m "feat: add local finance and water tracking" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 7: Add local backup, restore, and database recovery

**Files:**
- Modify: `FluentFlyoutWPF/Somnia/Data/SomniaBackupService.cs`
- Modify: `FluentFlyoutWPF/Somnia/SomniaRuntime.cs`
- Create: `FluentFlyoutWPF/Somnia/ViewModels/LocalDataViewModel.cs`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/LocalDataPage.xaml`
- Create: `FluentFlyoutWPF/Somnia/Views/Pages/LocalDataPage.xaml.cs`
- Modify: `FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml`
- Modify: `FluentFlyoutWPF/Somnia/ViewModels/SomniaShellViewModel.cs`
- Test: `FluentFlyout.Tests/Somnia/SomniaBackupServiceTests.cs`

**Interfaces:**
- Produces: `SomniaBackupService.CreateBackupAsync(string destinationPath, CancellationToken cancellationToken = default) -> Task`.
- Produces: `SomniaBackupService.RestoreBackupAsync(string sourcePath, CancellationToken cancellationToken = default) -> Task`.
- Consumes: the shared SQLite database and migration-safety operation from Task 2.

- [ ] **Step 1: Write failing backup and restore tests**

  Add `CreateBackupAsync_CreatesVersionedReadableBackup`, `RestoreBackupAsync_RestoresAllModuleRecords`, `RestoreBackupAsync_RejectsInvalidFileWithoutReplacingDatabase`, `RestoreBackupAsync_RejectsUnsupportedSchemaVersion`, and `RestoreBackupAsync_CreatesSafetyCopyBeforeReplacement`.

- [ ] **Step 2: Run the focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter FullyQualifiedName~SomniaBackupServiceTests`

  Expected: FAIL because user-requested backup and restore operations do not exist.

- [ ] **Step 3: Implement consistent backup and validated restore**

  Use SQLite's backup operation rather than copying an open database file. Store a format/schema version, run integrity validation before restore, and create a safety copy before replacing the active database. Reject invalid or unsupported files without changing active data. Register `SomniaBackupService` in `SomniaRuntime`. Explain in the UI that backup files contain local personal data and are not encrypted or uploaded.

- [ ] **Step 4: Add native backup/restore controls**

  Add file dialogs for choosing a backup destination/source, show progress and explicit failures, and confirm before restore. Keep the Somnia window usable after a rejected backup.

- [ ] **Step 5: Run backup, database, and complete tests**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Expected: PASS; invalid restore leaves the live database and its rows unchanged.

- [ ] **Step 6: Commit data safety**

  ```powershell
  git add FluentFlyoutWPF/Somnia/Data/SomniaBackupService.cs FluentFlyoutWPF/Somnia/SomniaRuntime.cs FluentFlyoutWPF/Somnia/ViewModels/LocalDataViewModel.cs FluentFlyoutWPF/Somnia/Views/Pages/LocalDataPage.xaml FluentFlyoutWPF/Somnia/Views/Pages/LocalDataPage.xaml.cs FluentFlyoutWPF/Somnia/Views/SomniaWindow.xaml FluentFlyoutWPF/Somnia/ViewModels/SomniaShellViewModel.cs FluentFlyout.Tests/Somnia/SomniaBackupServiceTests.cs
  git commit -m "feat: add local Somnia backup and restore" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 8: Connect module summaries and complete Somnia branding/localization

**Files:**
- Modify: `FluentFlyoutWPF/Somnia/ViewModels/SomniaShellViewModel.cs`
- Modify: `FluentFlyoutWPF/Somnia/ViewModels/OrbitViewModel.cs`
- Modify: `FluentFlyoutWPF/Somnia/Views/Pages/OrbitPage.xaml`
- Modify: `FluentFlyoutWPF/Somnia/Views/Pages/OrbitPage.xaml.cs`
- Modify: `FluentFlyoutWPF/MainWindow.xaml`
- Modify: `FluentFlyoutWPF/Resources/Localization/Dictionary-*.xaml`
- Create: `FluentFlyout.Tests/Somnia/SomniaLocalizationTests.cs`
- Test: `FluentFlyout.Tests/Somnia/OrbitViewModelTests.cs`
- Modify: `FluentFlyout.Tests/OfflineRuntimeBoundaryTests.cs`
- Modify: `README.md`
- Modify: `README.tr.md`

**Interfaces:**
- Produces: an Orbit dashboard that requests persisted module summaries from the module services and supports native module navigation.
- Produces: a consistent set of Somnia resource keys in all 29 locale dictionaries.
- Consumes: the service contracts from Tasks 3–7.

- [ ] **Step 1: Write failing integration and localization tests**

  Add `SomniaLocalizationTests.AllDictionariesContainSomniaKeys` and an Orbit view-model test `RefreshAsync_UsesPersistedModuleSummaries`. Extend the offline boundary test to assert the WPF project has no WebView, HTTP-client, local-server, or Node-runtime dependency.

- [ ] **Step 2: Run focused tests and verify failure**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64 --filter "FullyQualifiedName~SomniaLocalizationTests|FullyQualifiedName~OfflineRuntimeBoundaryTests"`

  Expected: FAIL until the Somnia resource keys and module-backed summaries exist.

- [ ] **Step 3: Connect real module summaries and local preferences**

  Replace placeholder counts and badges in Orbit with values calculated from SQLite-backed services. Keep app identity and local module preferences separate from authentication or subscriptions.

- [ ] **Step 4: Add Somnia branding and translations**

  Set Somnia as the visible life-app window title and tray command, add native page labels and validation/error messages to all 29 supported language dictionaries, and update the English and Turkish README instructions. Do not remove FluentFlyout's license notices or change its media-window behavior.

- [ ] **Step 5: Run the complete test suite and WPF build**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Run: `dotnet build .\FluentFlyoutWPF\FluentFlyout.csproj -c Debug -p:Platform=x64`

  Expected: both PASS; locale resources parse and offline tests find no newly added web/backend runtime.

- [ ] **Step 6: Commit integration and branding**

  ```powershell
  git add FluentFlyoutWPF/Somnia FluentFlyoutWPF/MainWindow.xaml FluentFlyoutWPF/Resources/Localization FluentFlyout.Tests/OfflineRuntimeBoundaryTests.cs FluentFlyout.Tests/Somnia/SomniaLocalizationTests.cs README.md README.tr.md
  git commit -m "feat: integrate Somnia branding and summaries" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Task 9: Publish and verify the single-file Windows executable

**Files:**
- Create: `FluentFlyoutWPF/Properties/PublishProfiles/Somnia-win-x64.pubxml`
- Modify: `FluentFlyoutWPF/FluentFlyout.csproj`
- Modify: `README.md`
- Modify: `README.tr.md`
- Test: `FluentFlyout.Tests/Somnia/SomniaLaunchRequestTests.cs`
- Test: complete `FluentFlyout.Tests` suite

**Interfaces:**
- Produces: self-contained `Somnia.exe` for `win-x64`, with no separately required Node, PostgreSQL, or .NET runtime installation.
- Consumes: the complete WPF app and verified offline/database behavior from Tasks 1–8.

- [ ] **Step 1: Add a reproducible publish profile**

  Configure `RuntimeIdentifier=win-x64`, `SelfContained=true`, `PublishSingleFile=true`, and `AssemblyName=Somnia` in the publish profile; include native libraries for self-extraction where required by SQLite. Keep LocalAppData data storage outside the publish directory.

- [ ] **Step 2: Run unit tests before packaging**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Expected: PASS.

- [ ] **Step 3: Publish the self-contained executable**

  Run: `dotnet publish .\FluentFlyoutWPF\FluentFlyout.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:AssemblyName=Somnia`

  Expected: publish succeeds and produces `Somnia.exe` in the `win-x64\publish` output.

- [ ] **Step 4: Verify launch modes, persistence, and release contents**

  Run the published executable with no argument and confirm the existing tray/media behavior is preserved. Run it with `--somnia` and confirm the Somnia window opens, including when a tray host is already running. Add/edit a note and transaction, restart the executable, and confirm data remains under `%LocalAppData%\\Somnia\\somnia.db`. Confirm the publish output does not require Node, PostgreSQL, WebView, or a separately installed .NET runtime.

- [ ] **Step 5: Run final regression checks**

  Run: `dotnet test .\FluentFlyout.Tests\FluentFlyout.Tests.csproj -c Debug -p:Platform=x64`

  Expected: PASS; existing media, settings, tray, offline-boundary, and compatibility tests all remain green.

- [ ] **Step 6: Commit the release configuration and instructions**

  ```powershell
  git add FluentFlyoutWPF/Properties/PublishProfiles/Somnia-win-x64.pubxml FluentFlyoutWPF/FluentFlyout.csproj FluentFlyout.Tests/Somnia/SomniaLaunchRequestTests.cs README.md README.tr.md
  git commit -m "build: publish Somnia as a single-file app" --trailer "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>"
  ```

## Handoff

Do not begin implementation until the user has reviewed and approved this
implementation plan. At execution time, use the execution method the user
chooses and keep each task independently verified.
