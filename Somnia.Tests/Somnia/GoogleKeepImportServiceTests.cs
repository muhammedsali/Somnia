// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.IO.Compression;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.ViewModels;
using Xunit;

namespace Somnia.Tests.Somnia;

// Google Keep Takeout (.zip / .json) ayrıştırma, tekrar korumalı içe aktarma ve kontrol listesi testleri.
// Tests for Google Keep Takeout (.zip / .json) parsing, deduplicated import, and inline checklist toggling.
public sealed class GoogleKeepImportServiceTests
{
    [Fact]
    public void Parser_ExtractsTitleContentChecklistColorLabelsAndFlags()
    {
        const string keepJson = """
            {
              "color": "BLUE",
              "isTrashed": false,
              "isPinned": true,
              "isArchived": false,
              "title": "Projeler",
              "listContent": [
                { "text": "Fren algılama", "isChecked": false },
                { "text": "Jarvis asistan", "isChecked": true }
              ],
              "labels": [
                { "name": "Yazılım" },
                { "name": "Önemli" }
              ],
              "createdTimestampUsec": 1735200000000000,
              "userEditedTimestampUsec": 1735286400000000
            }
            """;

        ParsedKeepNote? parsed = GoogleKeepJsonParser.Parse(keepJson);

        Assert.NotNull(parsed);
        Assert.Equal("Projeler", parsed!.Title);
        Assert.Equal("#38BDF8", parsed.ColorHex);
        Assert.Equal("Yazılım", parsed.FolderName);
        Assert.Equal("Yazılım, Önemli", parsed.Tag);
        Assert.True(parsed.IsPinned);
        Assert.False(parsed.IsArchived);
        Assert.False(parsed.IsTrashed);
        Assert.Equal(2, parsed.ChecklistItems.Count);
        Assert.Equal("Fren algılama", parsed.ChecklistItems[0].Text);
        Assert.False(parsed.ChecklistItems[0].IsChecked);
        Assert.Equal("Jarvis asistan", parsed.ChecklistItems[1].Text);
        Assert.True(parsed.ChecklistItems[1].IsChecked);
    }

    [Fact]
    public async Task ImportFromZipAsync_ImportsKeepNotesSkipsTrashAndDeduplicatesOnReimport()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"somnia-keep-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string dbPath = Path.Combine(tempDir, "somnia.db");
        string zipPath = Path.Combine(tempDir, "takeout-keep.zip");

        try
        {
            IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(dbPath);
            using (SomniaDbContext ctx = await factory.CreateDbContextAsync())
            {
                await ctx.Database.EnsureCreatedAsync();
            }

            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                WriteZipEntry(zip, "Takeout/Keep/Fikir.json", """
                    {
                      "color": "PURPLE",
                      "isTrashed": false,
                      "isPinned": true,
                      "isArchived": false,
                      "title": "Oyun Fikri",
                      "textContent": "Sadece belli günlerde oynanan oyun",
                      "labels": [{ "name": "Fikirler" }],
                      "createdTimestampUsec": 1735200000000000,
                      "userEditedTimestampUsec": 1735200010000000
                    }
                    """);

                WriteZipEntry(zip, "Takeout/Keep/Liste.json", """
                    {
                      "color": "GREEN",
                      "isTrashed": false,
                      "isPinned": false,
                      "isArchived": false,
                      "title": "Alışveriş",
                      "listContent": [
                        { "text": "Kahve", "isChecked": false },
                        { "text": "Defter", "isChecked": true }
                      ],
                      "createdTimestampUsec": 1735200020000000,
                      "userEditedTimestampUsec": 1735200030000000
                    }
                    """);

                WriteZipEntry(zip, "Takeout/Keep/Cop.json", """
                    {
                      "isTrashed": true,
                      "title": "Silinen Not",
                      "textContent": "Bu aktarılmamalı"
                    }
                    """);
            }

            GoogleKeepImportService importer = new(factory);
            GoogleKeepImportReport firstRun = await importer.ImportFromZipAsync(zipPath);

            Assert.Equal(2, firstRun.ImportedCount);
            Assert.Equal(0, firstRun.UpdatedCount);
            Assert.Equal(1, firstRun.SkippedTrashedCount);
            Assert.Equal(2, firstRun.CreatedFoldersCount);

            // Aynı arşiv ikinci kez seçildiğinde kopya not üretmez, mevcutları günceller.
            // Re-importing the same archive updates matches instead of creating duplicate notes.
            GoogleKeepImportReport secondRun = await importer.ImportFromZipAsync(zipPath);
            Assert.Equal(0, secondRun.ImportedCount);
            Assert.Equal(2, secondRun.UpdatedCount);

            NotesService notesService = new(factory);
            NotesViewModel viewModel = new(notesService, importer, googleSyncCoordinator: null);
            await viewModel.LoadAsync();

            Assert.Equal(2, viewModel.Notes.Count);
            NoteSummary checklistNote = Assert.Single(viewModel.Notes, n => n.Title == "Alışveriş");
            Assert.Equal(2, checklistNote.ChecklistItems.Count);
            Assert.False(checklistNote.ChecklistItems[0].IsChecked);

            // Kart üzerinden kontrol listesi öğesini doğrudan işaretle.
            // Toggle checklist item directly through NotesViewModel.
            await viewModel.ToggleChecklistItemAsync(checklistNote, displayOrder: 0, isChecked: true);
            NoteSummary reloaded = Assert.Single(viewModel.Notes, n => n.Title == "Alışveriş");
            Assert.True(reloaded.ChecklistItems[0].IsChecked);

            // Kontrol listesi maddesi içinde arama çalışmalı.
            // Search should also match checklist item text.
            viewModel.SearchText = "Kahve";
            Assert.Single(viewModel.VisibleNotes);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { }
            }
        }
    }

    private static void WriteZipEntry(ZipArchive archive, string entryName, string content)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName);
        using Stream stream = entry.Open();
        using StreamWriter writer = new(stream, Encoding.UTF8);
        writer.Write(content);
    }
}
