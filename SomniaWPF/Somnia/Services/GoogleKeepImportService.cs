// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.IO.Compression;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Google Takeout (Keep) .zip arşivlerinden veya .json dosyalarından notları tekrar oluşturmadan SQLite'a aktarır.
// Imports Google Keep notes from Takeout .zip archives or .json files into SQLite with deduplication.
public sealed class GoogleKeepImportService(IDbContextFactory<SomniaDbContext> dbContextFactory)
    : IGoogleKeepImportService
{
    public async Task<GoogleKeepImportReport> ImportFromZipAsync(
        string zipFilePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(zipFilePath);
        if (!File.Exists(zipFilePath))
        {
            throw new FileNotFoundException("Seçilen Google Takeout arşivi bulunamadı.", zipFilePath);
        }

        List<(string Name, string Json)> payloads = [];
        using (ZipArchive archive = ZipFile.OpenRead(zipFilePath))
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Takeout içindeki üst bilgi JSON dosyalarını (archive_browser vb.) değil Keep notlarını al.
                // Skip non-note metadata files inside Takeout archives.
                if (string.Equals(entry.Name, "archive_browser.json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                await using Stream stream = entry.Open();
                using StreamReader reader = new(stream, Encoding.UTF8);
                string json = await reader.ReadToEndAsync(cancellationToken);
                payloads.Add((Path.GetFileNameWithoutExtension(entry.Name), json));
            }
        }

        return await ImportPayloadsAsync(payloads, cancellationToken);
    }

    public async Task<GoogleKeepImportReport> ImportFromJsonFilesAsync(
        IReadOnlyList<string> jsonFilePaths,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(jsonFilePaths);

        List<(string Name, string Json)> payloads = [];
        foreach (string path in jsonFilePaths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            string json = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken);
            payloads.Add((Path.GetFileNameWithoutExtension(path), json));
        }

        return await ImportPayloadsAsync(payloads, cancellationToken);
    }

    private async Task<GoogleKeepImportReport> ImportPayloadsAsync(
        IReadOnlyList<(string Name, string Json)> payloads,
        CancellationToken cancellationToken)
    {
        int imported = 0;
        int updated = 0;
        int skippedTrashed = 0;
        int skippedEmpty = 0;
        int createdFolders = 0;

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<NoteFolderEntity> folders = await context.NoteFolders
            .OrderBy(f => f.DisplayOrder)
            .ThenBy(f => f.Id)
            .ToListAsync(cancellationToken);

        List<NoteEntity> existingNotes = await context.Notes
            .Include(n => n.ChecklistItems)
            .Where(n => !n.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach ((string fileName, string json) in payloads)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ParsedKeepNote? parsed;
            try
            {
                parsed = GoogleKeepJsonParser.Parse(json, fileName);
            }
            catch
            {
                skippedEmpty++;
                continue;
            }

            if (parsed is null)
            {
                skippedEmpty++;
                continue;
            }

            if (parsed.IsTrashed)
            {
                skippedTrashed++;
                continue;
            }

            bool hasBody = !string.IsNullOrWhiteSpace(parsed.Content) || parsed.ChecklistItems.Count > 0;
            bool hasMeaningfulTitle = !string.IsNullOrWhiteSpace(parsed.Title) &&
                                      !string.Equals(parsed.Title, "Başlıksız Not", StringComparison.Ordinal);
            if (!hasBody && !hasMeaningfulTitle)
            {
                skippedEmpty++;
                continue;
            }

            (NoteFolderEntity folder, bool folderWasCreated) = await EnsureFolderAsync(
                context,
                folders,
                parsed.FolderName,
                cancellationToken);
            if (folderWasCreated)
            {
                createdFolders++;
            }

            // Aynı başlık + oluşturma zamanı veya birebir aynı içerikli not varsa yinelenmesini önle.
            // Deduplicate against existing notes matching created timestamp or identical title+body.
            NoteEntity? existing = FindExistingMatch(existingNotes, parsed);
            if (existing is not null)
            {
                existing.FolderId = folder.Id;
                existing.Folder = folder;
                existing.Title = parsed.Title;
                existing.Content = parsed.Content;
                existing.Tag = parsed.Tag;
                existing.Color = parsed.ColorHex;
                existing.IsPinned = parsed.IsPinned;
                existing.IsArchived = parsed.IsArchived;
                existing.UpdatedAt = parsed.UpdatedAtUtc;

                if (existing.ChecklistItems.Count > 0)
                {
                    context.NoteChecklistItems.RemoveRange(existing.ChecklistItems);
                    existing.ChecklistItems.Clear();
                }

                foreach (NoteChecklistItemDraft item in parsed.ChecklistItems)
                {
                    existing.ChecklistItems.Add(new NoteChecklistItemEntity
                    {
                        Text = item.Text,
                        IsChecked = item.IsChecked,
                        DisplayOrder = item.DisplayOrder
                    });
                }

                updated++;
                continue;
            }

            NoteEntity entity = new()
            {
                FolderId = folder.Id,
                Folder = folder,
                Title = parsed.Title,
                Content = parsed.Content,
                Tag = parsed.Tag,
                Color = parsed.ColorHex,
                IsPinned = parsed.IsPinned,
                IsArchived = parsed.IsArchived,
                CreatedAt = parsed.CreatedAtUtc,
                UpdatedAt = parsed.UpdatedAtUtc,
                ChecklistItems = parsed.ChecklistItems
                    .Select(item => new NoteChecklistItemEntity
                    {
                        Text = item.Text,
                        IsChecked = item.IsChecked,
                        DisplayOrder = item.DisplayOrder
                    })
                    .ToList()
            };

            context.Notes.Add(entity);
            existingNotes.Add(entity);
            imported++;
        }

        await context.SaveChangesAsync(cancellationToken);
        return new GoogleKeepImportReport(imported, updated, skippedTrashed, skippedEmpty, createdFolders);
    }

    private static NoteEntity? FindExistingMatch(List<NoteEntity> existingNotes, ParsedKeepNote parsed) =>
        existingNotes.FirstOrDefault(note =>
            (Math.Abs((note.CreatedAt - parsed.CreatedAtUtc).TotalSeconds) < 2.0 &&
             string.Equals(note.Title, parsed.Title, StringComparison.OrdinalIgnoreCase)) ||
            (string.Equals(note.Title, parsed.Title, StringComparison.OrdinalIgnoreCase) &&
             string.Equals(note.Content, parsed.Content, StringComparison.Ordinal) &&
             note.ChecklistItems.Count == parsed.ChecklistItems.Count));

    private static async Task<(NoteFolderEntity Folder, bool Created)> EnsureFolderAsync(
        SomniaDbContext context,
        List<NoteFolderEntity> folders,
        string folderName,
        CancellationToken cancellationToken)
    {
        string normalized = string.IsNullOrWhiteSpace(folderName) ? "Genel" : folderName.Trim();
        NoteFolderEntity? existing = folders.FirstOrDefault(f =>
            string.Equals(f.Name, normalized, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return (existing, false);
        }

        NoteFolderEntity created = new()
        {
            Name = normalized,
            DisplayOrder = folders.Count == 0 ? 0 : folders.Max(f => f.DisplayOrder) + 1
        };
        context.NoteFolders.Add(created);
        await context.SaveChangesAsync(cancellationToken);
        folders.Add(created);
        return (created, true);
    }
}
