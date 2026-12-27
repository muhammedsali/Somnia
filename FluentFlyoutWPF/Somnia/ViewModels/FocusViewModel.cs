using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services.Interfaces;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Odak / Pomodoro modülü ViewModel'i: canlı geri sayım ve SQLite oturum kaydı.
// Focus / Pomodoro module ViewModel: live countdown timer and SQLite session persistence.
public partial class FocusViewModel : ObservableObject, IDisposable
{
    private readonly IFocusService focusService;
    private readonly DispatcherTimer? timer;
    private int totalSeconds = 25 * 60;
    private int remainingSeconds = 25 * 60;

    public FocusViewModel(IFocusService focusService, bool enableTimer = true)
    {
        this.focusService = focusService;
        if (enableTimer)
        {
            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += async (_, _) => await OnTimerTickAsync();
        }
    }

    [ObservableProperty]
    private FocusOverview? overview;

    [ObservableProperty]
    private string sessionTitle = "Derin Çalışma";

    [ObservableProperty]
    private string selectedMode = "Focus";

    [ObservableProperty]
    private int durationMinutes = 25;

    [ObservableProperty]
    private bool isRunning;

    [ObservableProperty]
    private string formattedRemaining = "25:00";

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Overview = await focusService.GetOverviewAsync(DateOnly.FromDateTime(DateTime.Now), cancellationToken);
    }

    [RelayCommand]
    private void SelectPreset(string presetKey)
    {
        StopTimer();
        (SelectedMode, DurationMinutes, SessionTitle) = presetKey switch
        {
            "ShortBreak" => ("ShortBreak", 5, "Kısa Mola"),
            "LongBreak" => ("LongBreak", 15, "Uzun Mola"),
            "Deep50" => ("Focus", 50, "Derin Odak (50 dk)"),
            _ => ("Focus", 25, "Pomodoro (25 dk)")
        };

        totalSeconds = DurationMinutes * 60;
        remainingSeconds = totalSeconds;
        UpdateTimerDisplay();
    }

    [RelayCommand]
    private void ToggleStartPause()
    {
        if (IsRunning)
        {
            StopTimer();
            StatusMessage = "Zamanlayıcı duraklatıldı.";
            HasStatusMessage = true;
            return;
        }

        if (remainingSeconds <= 0)
        {
            totalSeconds = Math.Max(1, DurationMinutes) * 60;
            remainingSeconds = totalSeconds;
        }

        IsRunning = true;
        HasStatusMessage = false;
        timer?.Start();
    }

    [RelayCommand]
    private void ResetTimer()
    {
        StopTimer();
        totalSeconds = Math.Max(1, DurationMinutes) * 60;
        remainingSeconds = totalSeconds;
        UpdateTimerDisplay();
        HasStatusMessage = false;
    }

    [RelayCommand]
    private async Task CompleteAndSaveNowAsync()
    {
        StopTimer();
        int elapsedMinutes = Math.Max(1, (int)Math.Round((totalSeconds - remainingSeconds) / 60d));
        int minutesToSave = remainingSeconds == totalSeconds ? Math.Max(1, DurationMinutes) : elapsedMinutes;
        await SaveCompletedSessionAsync(minutesToSave);
        remainingSeconds = totalSeconds;
        UpdateTimerDisplay();
    }

    [RelayCommand]
    private async Task DeleteSessionAsync(int sessionId)
    {
        await focusService.DeleteSessionAsync(sessionId);
        await LoadAsync();
    }

    public void Dispose()
    {
        timer?.Stop();
    }

    private async Task OnTimerTickAsync()
    {
        if (!IsRunning)
        {
            return;
        }

        remainingSeconds = Math.Max(0, remainingSeconds - 1);
        UpdateTimerDisplay();

        if (remainingSeconds == 0)
        {
            StopTimer();
            await SaveCompletedSessionAsync(DurationMinutes);
            remainingSeconds = totalSeconds;
            UpdateTimerDisplay();
        }
    }

    private async Task SaveCompletedSessionAsync(int minutes)
    {
        await focusService.RecordSessionAsync(new FocusSessionDraft(
            string.IsNullOrWhiteSpace(SessionTitle) ? "Odak Oturumu" : SessionTitle.Trim(),
            minutes,
            SelectedMode));
        StatusMessage = $"Harika! {minutes} dakikalık \"{SessionTitle}\" oturumu kaydedildi.";
        HasStatusMessage = true;
        await LoadAsync();
    }

    private void StopTimer()
    {
        IsRunning = false;
        timer?.Stop();
    }

    private void UpdateTimerDisplay()
    {
        TimeSpan span = TimeSpan.FromSeconds(remainingSeconds);
        FormattedRemaining = $"{(int)span.TotalMinutes:D2}:{span.Seconds:D2}";
        ProgressPercent = totalSeconds > 0
            ? Math.Clamp((double)(totalSeconds - remainingSeconds) * 100d / totalSeconds, 0, 100)
            : 0;
    }
}
