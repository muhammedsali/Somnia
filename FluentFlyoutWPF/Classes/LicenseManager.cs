// Copyright (c) 2024-2026 The FluentFlyout Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace FluentFlyout.Classes;

public sealed class LicenseManager
{
    private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();
    private static readonly LicenseManager _instance = new();

    private bool _isInitialized;
    private bool _isPremiumUnlocked;

    public static LicenseManager Instance => _instance;

    public bool IsPremiumUnlocked => _isPremiumUnlocked;

    private LicenseManager()
    {
    }

    public Task InitializeAsync()
    {
        if (_isInitialized)
            return Task.CompletedTask;

#if GITHUB_RELEASE
        _isPremiumUnlocked = true;
#else
        _isPremiumUnlocked = false;
#endif

        _isInitialized = true;
        Logger.Info("Offline licensing initialized. Premium unlocked: {PremiumUnlocked}", _isPremiumUnlocked);
        return Task.CompletedTask;
    }
}
