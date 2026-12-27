// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Google Keep dışa aktarım (.zip veya .json) kaynaklarından notları Somnia veritabanına aktaran sözleşme.
// Contract for importing notes from Google Keep Takeout (.zip or .json) exports into Somnia.
public interface IGoogleKeepImportService
{
    Task<GoogleKeepImportReport> ImportFromZipAsync(string zipFilePath, CancellationToken cancellationToken = default);

    Task<GoogleKeepImportReport> ImportFromJsonFilesAsync(
        IReadOnlyList<string> jsonFilePaths,
        CancellationToken cancellationToken = default);
}
