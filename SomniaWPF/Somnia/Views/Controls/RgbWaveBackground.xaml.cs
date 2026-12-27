// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SomniaWPF.Classes;
using SomniaWPF.Somnia.Theming;

namespace SomniaWPF.Somnia.Views.Controls;

// Tüm pencere arka planında Siyah, Beyaz veya RGB klavye benzeri dalgalı hareketli temayı çizer.
// Renders Dark (Black), Light (White), or animated RGB keyboard-style wave backdrop across the entire window.
public partial class RgbWaveBackground : UserControl
{
    // Saniyede faz kayma hızı (derece/sn): ~11.2 saniyede tam bir RGB gökkuşağı dalgası akar.
    // Phase speed in degrees per second (~11.2 seconds per full RGB rainbow wave cycle).
    private const double DegreesPerSecond = 32.0;

    // Paylaşılan global saat: aynı anda açık olan pencerelerin RGB dalgası senkronize akar.
    // Shared global clock so multiple open windows keep their RGB wave seamlessly synchronized.
    private static readonly Stopwatch SharedWaveClock = Stopwatch.StartNew();

    private readonly IRgbWavePaletteCalculator _paletteCalculator;
    private readonly DispatcherTimer _waveTimer;
    private Window? _hostWindow;
    private SomniaThemeMode _activeMode = SomniaThemeMode.RgbWave;

    public RgbWaveBackground()
        : this(new RgbWavePaletteCalculator())
    {
    }

    internal RgbWaveBackground(IRgbWavePaletteCalculator paletteCalculator)
    {
        _paletteCalculator = paletteCalculator;
        InitializeComponent();

        _waveTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _waveTimer.Tick += WaveTimer_Tick;
    }

    private void RgbWaveBackground_Loaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        ThemeManager.ThemeChanged += OnThemeChanged;

        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is not null)
        {
            _hostWindow.StateChanged -= HostWindow_StateChanged;
            _hostWindow.StateChanged += HostWindow_StateChanged;
            _hostWindow.IsVisibleChanged -= HostWindow_IsVisibleChanged;
            _hostWindow.IsVisibleChanged += HostWindow_IsVisibleChanged;
        }

        ApplyMode(ThemeManager.CurrentMode);
    }

    private void RgbWaveBackground_Unloaded(object sender, RoutedEventArgs e)
    {
        _waveTimer.Stop();
        ThemeManager.ThemeChanged -= OnThemeChanged;

        if (_hostWindow is not null)
        {
            _hostWindow.StateChanged -= HostWindow_StateChanged;
            _hostWindow.IsVisibleChanged -= HostWindow_IsVisibleChanged;
            _hostWindow = null;
        }
    }

    private void OnThemeChanged(SomniaThemeMode mode)
    {
        if (!Dispatcher.CheckAccess())
        {
            _ = Dispatcher.InvokeAsync(() => ApplyMode(mode));
            return;
        }

        ApplyMode(mode);
    }

    private void HostWindow_StateChanged(object? sender, EventArgs e) => UpdateTimerRunningState();

    private void HostWindow_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateTimerRunningState();

    // Seçilen temaya göre katman görünürlüğünü ve renklerini anında günceller.
    // Immediately configures backdrop layers and animation state for the selected theme mode.
    public void ApplyMode(SomniaThemeMode mode)
    {
        _activeMode = mode;

        switch (mode)
        {
            case SomniaThemeMode.Light:
                _waveTimer.Stop();
                BaseStop0.Color = Color.FromRgb(0xF7, 0xF9, 0xFC);
                BaseStop1.Color = Color.FromRgb(0xED, 0xF1, 0xF7);
                WaveLayer.Visibility = Visibility.Collapsed;
                PrimaryGlowLayer.Visibility = Visibility.Collapsed;
                SecondaryGlowLayer.Visibility = Visibility.Collapsed;
                ContrastVeilLayer.Visibility = Visibility.Collapsed;
                break;

            case SomniaThemeMode.Dark:
                _waveTimer.Stop();
                BaseStop0.Color = Color.FromRgb(0x0A, 0x0C, 0x10);
                BaseStop1.Color = Color.FromRgb(0x11, 0x14, 0x1C);
                WaveLayer.Visibility = Visibility.Collapsed;
                PrimaryGlowLayer.Visibility = Visibility.Collapsed;
                SecondaryGlowLayer.Visibility = Visibility.Collapsed;
                ContrastVeilLayer.Visibility = Visibility.Collapsed;
                break;

            default:
                BaseStop0.Color = Color.FromRgb(0x07, 0x0A, 0x12);
                BaseStop1.Color = Color.FromRgb(0x0C, 0x10, 0x1C);
                WaveLayer.Visibility = Visibility.Visible;
                PrimaryGlowLayer.Visibility = Visibility.Visible;
                SecondaryGlowLayer.Visibility = Visibility.Visible;
                ContrastVeilLayer.Visibility = Visibility.Visible;
                RenderCurrentWaveFrame();
                UpdateTimerRunningState();
                break;
        }
    }

    private void UpdateTimerRunningState()
    {
        bool shouldAnimate = _activeMode == SomniaThemeMode.RgbWave
            && IsLoaded
            && (_hostWindow is null || (_hostWindow.IsVisible && _hostWindow.WindowState != WindowState.Minimized));

        if (shouldAnimate)
        {
            if (!_waveTimer.IsEnabled)
            {
                _waveTimer.Start();
            }
        }
        else if (_waveTimer.IsEnabled)
        {
            _waveTimer.Stop();
        }
    }

    private void WaveTimer_Tick(object? sender, EventArgs e)
    {
        RenderCurrentWaveFrame();
    }

    private void RenderCurrentWaveFrame()
    {
        double phase = SharedWaveClock.Elapsed.TotalSeconds * DegreesPerSecond;
        RgbWaveFrame frame = _paletteCalculator.ComputeFrame(phase);

        WaveStop0.Color = ToWpfColor(frame.Stop0);
        WaveStop1.Color = ToWpfColor(frame.Stop1);
        WaveStop2.Color = ToWpfColor(frame.Stop2);
        WaveStop3.Color = ToWpfColor(frame.Stop3);
        WaveStop4.Color = ToWpfColor(frame.Stop4);

        PrimaryGlowStop0.Color = ToWpfColor(frame.GlowPrimary);
        PrimaryGlowStop1.Color = Color.FromArgb(36, frame.Stop1.R, frame.Stop1.G, frame.Stop1.B);
        Point primaryPoint = new(frame.GlowPrimaryX, frame.GlowPrimaryY);
        PrimaryGlowBrush.Center = primaryPoint;
        PrimaryGlowBrush.GradientOrigin = primaryPoint;

        SecondaryGlowStop0.Color = ToWpfColor(frame.GlowSecondary);
        SecondaryGlowStop1.Color = Color.FromArgb(32, frame.Stop3.R, frame.Stop3.G, frame.Stop3.B);
        Point secondaryPoint = new(frame.GlowSecondaryX, frame.GlowSecondaryY);
        SecondaryGlowBrush.Center = secondaryPoint;
        SecondaryGlowBrush.GradientOrigin = secondaryPoint;
    }

    private static Color ToWpfColor(RgbColorValue value) =>
        Color.FromArgb(value.A, value.R, value.G, value.B);
}
