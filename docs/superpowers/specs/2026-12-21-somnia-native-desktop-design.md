# Somnia Native Desktop Design

## Intent

Somnia will grow from the existing FluentFlyout Windows application into a
personal, offline-first life-management desktop app. It will keep FluentFlyout's
media flyouts, system-tray behavior, and Windows integration while adding the
functional modules from `kisiselapp` as native WPF screens.

The user explicitly chose a separate Somnia main window and excluded fake
authentication and subscription screens. The six required functional areas are
Orbit, notes, finance, water tracking, tasks, and calendar.

## Goals

- Provide native WPF screens that fit the existing Windows 11 Fluent, Mica, and
  Acrylic design language. Do not host the Next.js app in WebView.
- Preserve the current media flyout, taskbar widget, settings window, tray
  options, startup behavior, and single-instance behavior.
- Persist Somnia data locally in SQLite without requiring PostgreSQL, Node.js,
  a separately running backend, or an internet connection.
- Deliver a self-contained, single-file Windows executable as the user-facing
  app artifact. Keep the SQLite database outside the executable so app updates
  do not overwrite user data.
- Migrate the product identity toward Somnia in small, verifiable steps.

## Non-goals

- Porting fake login, Google OAuth, subscriptions, payment flows, or cloud
  synchronization. These are not required for the offline personal app.
- Porting speculative future modules as functioning features. The web catalog
  currently contains cards without corresponding functional screens.
- Per-occurrence exceptions for recurring calendar events. V1 edits apply to the
  whole recurring series.
- Replacing or rewriting FluentFlyout's existing media and taskbar features.
- Importing the current web seed data as user data. The web project uses sample
  and in-memory state, not a durable personal database.
- Renaming every namespace, solution file, or repository in the first
  implementation stage.

## Current State and Evidence

### FluentFlyout

- The solution targets Windows 10.0.22000.0+ and uses WPF on .NET 10.
- `MainWindow` is a hidden, non-taskbar 310x116 media flyout. Its loaded handler
  hides it, initializes media/taskbar behavior, and the system tray controls
  access to settings or the media flyout.
- The tray left-click action is configurable. The existing settings window is
  a separate Mica WPF window with navigation for FluentFlyout settings.
- The application has a single-instance mechanism; a second launch currently
  signals the running instance to open settings.
- Existing WPF-UI, MicaWPF, and CommunityToolkit.Mvvm packages provide native UI
  and MVVM foundations that should be reused.

### kisiselapp

- The frontend has routes for landing, Orbit, store, notes, finance, water,
  tasks, calendar, settings, auth, and subscription.
- The source catalog contains 14 module cards, five initially installed. The
  project spec mentions 24 cards, but that count is not present in the current
  catalog source.
- Functional screens cover Orbit and module installation, folders and Keep-like
  notes, income/expense and category budgets, water logs and daily targets,
  task priorities/status, and calendar events/focus blocks/routines.
- Auth and subscription screens are demonstrations: the backend uses
  in-memory state and timestamp-shaped placeholder tokens rather than durable
  authentication or payment processing.
- The Prisma schema defines only `User`, `OrbitModule`, `NoteFolder`, and
  `Note`. Finance, water, task, and calendar records have no Prisma models.
  Backend services hold most module state in arrays, and the frontend falls
  back to seed values when API calls are unavailable. These values are not
  durable user records.
- Therefore, this is a native reimplementation of the working product
  behaviors and data contracts, not a direct conversion of a complete
  PostgreSQL schema.

## Approaches

1. **Separate native Somnia window — selected.** Add a full-size WPF window
   alongside the existing hidden media flyout and settings window. Reuse the
   existing WPF-UI/Mica resources, but keep the Somnia navigation and module
   screens in their own boundary. Add a dedicated tray command and a
   single-instance launch route for the desktop shortcut. This best preserves
   current behavior and keeps the new app maintainable.
2. **Turn the existing SettingsWindow into Somnia's main shell.** This reuses
   an existing navigation host but mixes life modules with the settings
   experience and increases regression risk in the existing settings flow.
   The user did not select this approach.
3. **Keep the web frontend and package a web host.** This conflicts with the
   requested native WPF experience and the requirement not to depend on a
   separate web/backend runtime; it is excluded.

## Proposed Architecture

### Window and application lifecycle

- Leave `MainWindow` responsible for the current media flyout and tray host.
- Add a separate `SomniaWindow` as the user-facing life-management window.
- Add an explicit “Open Somnia” tray command. Do not change the existing
  configurable tray left-click behavior or the settings command.
- Support opening Somnia from a desktop shortcut that invokes the same
  executable with a Somnia launch argument. Forward that request to the
  existing process through the current single-instance mechanism (or a
  dedicated event), without creating another media/tray host.
- Closing Somnia must not exit the tray process or dispose media services.
- Use the existing WPF-UI/Mica resources and MVVM toolkit. Add Somnia-specific
  views, view models, and services without repurposing the existing media
  flyout or settings pages.

### Local storage and data ownership

- Use EF Core SQLite as the local persistence layer. It provides explicit
  entity relationships and schema migrations for the module data.
- Store the database at `%LocalAppData%\\Somnia\\somnia.db`, not beside or
  inside the executable. Create the directory on first run; surface database
  initialization and migration errors rather than silently reverting to
  sample data.
- Keep existing FluentFlyout settings in their current settings store.
  Somnia's entities and preferences belong to the Somnia database.
- Seed only the built-in module catalog and default installation state. Start
  user-created notes, transactions, water logs, tasks, and calendar events
  empty; do not copy web demo records or hard-coded profile details.
- Use local `DateTime`/date boundaries consistently for daily water totals and
  date-based views. Store monetary values as decimal amounts, not formatted
  strings.
- Keep database access behind module services/repositories and use async I/O
  from view models. Apply migrations at startup with explicit logging and
  user-visible failure handling.

### Data model mapping

| Somnia entity | Source concepts and responsibility |
|---|---|
| `OrbitModule` | Built-in catalog metadata plus persisted installed state and orbit slot |
| `NoteFolder` | User-created folders and ordering |
| `Note` | Title, content, tag, color, pin/archive state, timestamps, and folder relation |
| `NoteChecklistItem` | Ordered checklist rows and checked state related to a note |
| `BudgetCategory` | Category name, budget limit, and display ordering |
| `FinanceTransaction` | Income/expense type, category, decimal amount, title, and transaction date |
| `WaterIntake` | Amount, label, and timestamp; daily totals derive from records |
| `TaskItem` | Title, category, priority, top-priority flag, due date, completion state, and timestamps |
| `CalendarEvent` | Title, start/end timestamps, event type, and location |
| `SomniaPreference` | Local app preferences needed by Somnia; separate from FluentFlyout settings |

The web API overview DTOs are presentation summaries, not durable entities.
Totals, percentages, badges, and counts should be derived from persisted
records instead of saved as duplicate state.

### Native module experience

- **Orbit:** Native home/dashboard showing installed modules, module summaries,
  and the central command/quick-action experience. Opening a module navigates
  inside `SomniaWindow`.
- **Module catalog:** Preserve the existing catalog and install/slot behavior.
  Catalog cards without implemented screens must be clearly marked unavailable
  or omitted from the active catalog; they must not appear to work when they do
  not.
- **Notes:** Folders; text and checklist notes; grid/list/table views; pin,
  color, archive, create, and edit behavior.
- **Finance:** Transaction create/list, category budgets, and totals derived
  from transactions.
- **Water:** Configurable daily target, intake logging, daily progress, history,
  and streaks derived from dated records.
- **Tasks:** Create, filter, complete, and prioritize tasks, including the
  daily top priorities.
- **Calendar:** Create and display events, focus blocks, and routines in a
  native timeline. Support one-time events and simple daily/weekly recurrence;
  edits to a recurring item apply to its whole series in V1.
- **Local backup and restore:** Let the user create a local backup file and
  restore it through native file dialogs. Validate the selected backup before
  replacement, create a safety backup before restore, and never upload data.
- **Local preferences:** Only settings relevant to the standalone offline
  experience. No account or subscription flows.

## Phased Delivery

1. **Baseline and compatibility:** Record current solution build/test status;
   identify existing tray, single-instance, media, taskbar, and settings
   regression checks. Do not rename or restructure the existing windows.
2. **Somnia entry point and shell:** Add `SomniaWindow`, native navigation,
   startup/second-instance routing, and the dedicated tray command. Verify that
   normal startup still creates exactly one media/tray host and that every
   existing launch path remains functional.
3. **SQLite foundation:** Add EF Core SQLite, the Somnia `DbContext`, entities,
   migrations, first-run directory/database initialization, catalog seeding,
   repository/service boundaries, and persistence tests. Verify restart
   persistence and migration failure reporting.
4. **Orbit and module catalog:** Implement native Orbit navigation, installed
   module state, slot rules, catalog filtering, and persisted installation
   choices.
5. **Notes:** Add folders, text/checklist CRUD, Keep-style display modes,
   pin/color/archive, ordering, and persistence tests.
6. **Tasks and calendar:** Implement daily priorities, filters, completion,
   event types, date/time editing, timeline rendering, and local persistence.
7. **Finance and water:** Implement transaction/budget calculations, water
   intake targets/history/streak calculations, validation, and persistence
   tests.
8. **Somnia integration and polish:** Connect Orbit summaries to real module
   data, add keyboard/focus/accessibility and responsive window behavior, apply
   Somnia branding to user-visible surfaces, and verify offline operation.
9. **Single-file release:** Publish a self-contained `win-x64` single-file
   executable first, verify the clean-machine launch path and database location,
   and document how to launch/open Somnia. Keep ARM64/MSIX packaging as a later
   follow-up unless the target machine requires it.

Each phase is independently buildable and testable. A phase is not complete
until its targeted tests pass and existing FluentFlyout behavior remains
unchanged.

## Success Criteria

- Somnia opens as a native WPF window from the desktop shortcut and tray while
  media flyout, taskbar widget, settings, and configurable tray interactions
  continue to work.
- The six required modules can create/update/read their records with data
  surviving app restarts and with no PostgreSQL, Node process, or internet
  requirement.
- First launch does not show hard-coded demo transactions, tasks, notes, or
  profile credentials.
- All listed module calculations derive from SQLite-backed records and have
  focused tests for persistence and edge cases.
- A self-contained, single-file Windows executable launches on the target
  Windows architecture; persistent database files remain in the user's local
  app-data directory across app upgrades.
- The application identifies itself as Somnia on the user-facing surfaces
  migrated in the branding phase, without an unrelated namespace/solution
  rename destabilizing the first release.

## Open Implementation Calls

- The first packaged target is `win-x64`; add ARM64 only if the target device
  or distribution requirement calls for it.
- The initial native database starts with the catalog and its default installed
  modules, but no sample personal records.
- The existing web catalog has 14 source entries, but only the six requested
  functional areas are in the initial native scope. Unimplemented future
  catalog entries must not be presented as working features.

## Decisions Confirmed After Review

- Seed the catalog with the five modules currently installed in the web source:
  notes, finance, water, tasks, and calendar. Preserve the existing eight-slot
  Orbit capacity. Orbit is the home experience, not a catalog slot.
- Add daily and weekly calendar recurrence in V1, with an interval and optional
  end date. Editing a recurring item applies to its whole series. Per-occurrence
  exceptions and monthly recurrence are deferred.
- Include manual local backup and restore in the initial release. Backups are
  versioned and validated; restore creates a safety copy first and never sends
  data over the network.
- Snapshot the water goal for each local date. A streak counts consecutive
  local dates that met that date's target; an incomplete current day does not
  end the streak until the day is over.
- Persist only Somnia-specific preferences: module installation/slot state,
  water goal history, and Somnia window geometry. Theme and existing media
  preferences remain in FluentFlyout's current settings store.
- Before applying a schema migration, create a recoverable database backup. If
  migration fails, preserve the original database, show a clear error, and stop
  Somnia startup instead of falling back to seed data.
- These decisions amend the phased delivery above: phase 5 includes daily and
  weekly recurrence; phase 7 includes validated local backup/restore and
  recovery checks across restart and date boundaries.
