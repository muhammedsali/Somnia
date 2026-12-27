// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Contracts;

// Google Keep Takeout (.zip veya .json) içe aktarma işleminin özet sonucunu taşır.
// Carries the summary report of a Google Keep Takeout (.zip or .json) import operation.
public sealed record GoogleKeepImportReport(
    int ImportedCount,
    int UpdatedCount,
    int SkippedTrashedCount,
    int SkippedEmptyCount,
    int CreatedFoldersCount);
