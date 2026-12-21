using System.IO;
using System.Xml.Linq;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class SomniaStartupLocalizationTests
{
    private static readonly string[] OrbitCatalogKeys =
    [
        "SomniaOrbitTitle",
        "SomniaOrbitInstalledModules",
        "SomniaOrbitSlotCount",
        "SomniaOrbitEmpty",
        "SomniaRemoveModule",
        "SomniaCatalogTitle",
        "SomniaCatalogUnavailableDescription",
        "SomniaInstalled",
        "SomniaComingSoon",
        "SomniaModuleNotes",
        "SomniaModuleFinance",
        "SomniaModuleWater",
        "SomniaModuleTasks",
        "SomniaModuleCalendar",
        "SomniaModuleFocus",
        "SomniaModuleHabits",
        "SomniaModuleJournal",
        "SomniaModuleHealth",
        "SomniaModuleSleep",
        "SomniaModuleGoals",
        "SomniaModuleRoutines",
        "SomniaModuleReading",
        "SomniaModuleShopping",
        "SomniaInstallModule",
        "SomniaOrbitFull"
    ];

    private static readonly string[] NotesKeys =
    [
        "SomniaNotesTitle",
        "SomniaNotesNewNote",
        "SomniaNotesNewChecklist",
        "SomniaNotesFolderName",
        "SomniaNotesSearch",
        "SomniaNotesFolders",
        "SomniaNotesAllNotes",
        "SomniaNotesPinned",
        "SomniaNotesArchived",
        "SomniaNotesEmpty",
        "SomniaNotesGrid",
        "SomniaNotesList",
        "SomniaNotesTable",
        "SomniaNotesSave",
        "SomniaNotesCancel",
        "SomniaNotesDelete",
        "SomniaNotesDeleteConfirm",
        "SomniaNotesEdit",
        "SomniaNotesTogglePin",
        "SomniaNotesToggleArchive",
        "SomniaNotesOperationFailed",
        "SomniaNotesTitleField",
        "SomniaNotesContentField",
        "SomniaNotesTagField",
        "SomniaNotesFolderField",
        "SomniaNotesColorField",
        "SomniaNotesChecklist",
        "SomniaNotesAddItem",
        "SomniaNotesAddFolder",
        "SomniaNotesItemPlaceholder",
        "SomniaNotesChecked"
    ];

    private static readonly string[] TaskCalendarKeys =
    [
        "SomniaTasksTitle",
        "SomniaTasksNewTask",
        "SomniaTasksCategoryField",
        "SomniaTasksPriorityField",
        "SomniaTasksDueAtField",
        "SomniaTasksTopPriority",
        "SomniaTasksAll",
        "SomniaTasksPending",
        "SomniaTasksCompleted",
        "SomniaTasksEmpty",
        "SomniaCalendarTitle",
        "SomniaCalendarNewEvent",
        "SomniaCalendarEventTypeField",
        "SomniaCalendarLocationField",
        "SomniaCalendarStartDateField",
        "SomniaCalendarStartTimeField",
        "SomniaCalendarDurationField",
        "SomniaCalendarFrequencyField",
        "SomniaCalendarFrequencyNone",
        "SomniaCalendarFrequencyDaily",
        "SomniaCalendarFrequencyWeekly",
        "SomniaCalendarIntervalField",
        "SomniaCalendarWeekdaysField",
        "SomniaCalendarEndDateField",
        "SomniaCalendarMeeting",
        "SomniaCalendarFocusBlock",
        "SomniaCalendarRoutine",
        "SomniaCalendarPrevious",
        "SomniaCalendarNext",
        "SomniaCalendarEmpty",
        "SomniaWorkspaceOperationFailed",
        "SomniaWorkspaceInvalidInput"
    ];

    private static readonly string[] FinanceWaterKeys =
    [
        "SomniaFinanceTitle",
        "SomniaFinancePreviousMonth",
        "SomniaFinanceNextMonth",
        "SomniaFinanceIncome",
        "SomniaFinanceExpense",
        "SomniaFinanceBalance",
        "SomniaFinanceNewTransaction",
        "SomniaFinanceTitleField",
        "SomniaFinanceTypeField",
        "SomniaFinanceTypeIncome",
        "SomniaFinanceTypeExpense",
        "SomniaFinanceCategoryField",
        "SomniaFinanceAmountField",
        "SomniaFinanceDateField",
        "SomniaFinanceAdd",
        "SomniaFinanceCategories",
        "SomniaFinanceBudgetField",
        "SomniaFinanceSaveBudget",
        "SomniaFinanceEmpty",
        "SomniaWaterTitle",
        "SomniaWaterProgress",
        "SomniaWaterRemaining",
        "SomniaWaterStreak",
        "SomniaWaterHistory",
        "SomniaWaterQuickIntake",
        "SomniaWaterAddGlass",
        "SomniaWaterAddBottle",
        "SomniaWaterTarget",
        "SomniaWaterSaveTarget",
        "SomniaWaterIntakeHistory",
        "SomniaWaterLabelGlass",
        "SomniaWaterLabelBottle"
    ];

    private static readonly string[] LocalDataKeys =
    [
        "SomniaLocalDataTitle",
        "SomniaLocalDataDescription",
        "SomniaLocalDataCreateBackup",
        "SomniaLocalDataRestoreBackup",
        "SomniaLocalDataPrivacyWarning",
        "SomniaLocalDataProgress",
        "SomniaLocalDataBackupComplete",
        "SomniaLocalDataRestoreComplete",
        "SomniaLocalDataOperationFailed",
        "SomniaLocalDataRestoreConfirmTitle",
        "SomniaLocalDataRestoreConfirm",
        "SomniaLocalDataSaveDialogTitle",
        "SomniaLocalDataOpenDialogTitle",
        "SomniaLocalDataBackupFileFilter"
    ];

    [Fact]
    public void AllDictionariesContainDatabaseFailureMessage()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement? resource = XDocument.Load(dictionary)
                .Descendants()
                .SingleOrDefault(element => (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == "SomniaDatabaseInitializationFailed");

            Assert.NotNull(resource);
            Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
        }
    }

    [Fact]
    public void AllDictionariesContainOrbitAndCatalogText()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement[] resources = XDocument.Load(dictionary)
                .Descendants()
                .ToArray();

            Assert.All(OrbitCatalogKeys, key =>
            {
                XElement? resource = resources.SingleOrDefault(element =>
                    (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == key);

                Assert.NotNull(resource);
                Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
            });
        }
    }

    [Fact]
    public void AllDictionariesContainNotesWorkspaceText()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement[] resources = XDocument.Load(dictionary)
                .Descendants()
                .ToArray();

            Assert.All(NotesKeys, key =>
            {
                XElement? resource = resources.SingleOrDefault(element =>
                    (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == key);

                Assert.NotNull(resource);
                Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
            });
        }
    }

    [Fact]
    public void AllDictionariesContainTaskAndCalendarText()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement[] resources = XDocument.Load(dictionary)
                .Descendants()
                .ToArray();

            Assert.All(TaskCalendarKeys, key =>
            {
                XElement? resource = resources.SingleOrDefault(element =>
                    (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == key);

                Assert.NotNull(resource);
                Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
            });
        }
    }

    [Fact]
    public void AllDictionariesContainFinanceAndWaterText()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement[] resources = XDocument.Load(dictionary)
                .Descendants()
                .ToArray();

            Assert.All(FinanceWaterKeys, key =>
            {
                XElement? resource = resources.SingleOrDefault(element =>
                    (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == key);

                Assert.NotNull(resource);
                Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
            });
        }
    }

    [Fact]
    public void AllDictionariesContainLocalDataText()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement[] resources = XDocument.Load(dictionary)
                .Descendants()
                .ToArray();

            Assert.All(LocalDataKeys, key =>
            {
                XElement? resource = resources.SingleOrDefault(element =>
                    (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == key);

                Assert.NotNull(resource);
                Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
            });
        }
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "FluentFlyoutWPF")) &&
                Directory.Exists(Path.Combine(directory.FullName, "FluentFlyout.Tests")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }
}
