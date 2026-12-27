// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Classes;

// Somnia'da tüm gelişmiş özellikler her sürümde kısıtlamasız ve ücretsiz olarak aktiftir.
// All advanced features in Somnia are permanently unlocked across every build configuration.
public sealed class LicenseManager
{
    private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();
    private static readonly LicenseManager _instance = new();

    private bool _isInitialized;

    public static LicenseManager Instance => _instance;

    public bool IsPremiumUnlocked => true;

    private LicenseManager()
    {
    }

    public Task InitializeAsync()
    {
        if (_isInitialized)
        {
            return Task.CompletedTask;
        }

        _isInitialized = true;
        Logger.Info("Somnia features initialized: all customization capabilities are unlocked.");
        return Task.CompletedTask;
    }
}
