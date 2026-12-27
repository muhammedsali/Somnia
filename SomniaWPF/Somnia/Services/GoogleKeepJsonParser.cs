// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services;

// Ayrıştırılmış tek bir Google Keep Takeout JSON not kaydı.
// Parsed representation of a single Google Keep Takeout JSON note entry.
public sealed record ParsedKeepNote(
    string Title,
    string Content,
    string Tag,
    string FolderName,
    string ColorHex,
    bool IsPinned,
    bool IsArchived,
    bool IsTrashed,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<NoteChecklistItemDraft> ChecklistItems);

// Google Keep Takeout JSON dosyalarını başlık, metin, kontrol listesi, renk, etiket ve tarihleriyle ayrıştırır.
// Parses Google Keep Takeout JSON files including title, body, checklists, colors, labels, and timestamps.
public static class GoogleKeepJsonParser
{
    private const string DefaultColorHex = "#F59E0B";
    private const string DefaultFolderName = "Genel";

    public static ParsedKeepNote? Parse(string jsonContent, string fallbackTitle = "")
    {
        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            return null;
        }

        using JsonDocument document = JsonDocument.Parse(jsonContent);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        bool isTrashed = ReadBool(root, "isTrashed");
        bool isPinned = ReadBool(root, "isPinned");
        bool isArchived = ReadBool(root, "isArchived");
        string title = ReadString(root, "title").Trim();
        string content = ReadString(root, "textContent");

        // Kontrol listesi maddelerini (listContent) okur. // Reads checklist items (listContent).
        List<NoteChecklistItemDraft> checklistItems = [];
        if (root.TryGetProperty("listContent", out JsonElement listElement) &&
            listElement.ValueKind == JsonValueKind.Array)
        {
            int order = 0;
            foreach (JsonElement itemElement in listElement.EnumerateArray())
            {
                if (itemElement.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string itemText = ReadString(itemElement, "text").Trim();
                if (string.IsNullOrEmpty(itemText))
                {
                    continue;
                }

                bool isChecked = ReadBool(itemElement, "isChecked");
                checklistItems.Add(new NoteChecklistItemDraft
                {
                    Text = itemText,
                    IsChecked = isChecked,
                    DisplayOrder = order++
                });
            }
        }

        // Ek (görsel/ses) açıklamaları varsa içeriğe not olarak ekler.
        // Appends attachment references when a Keep note has attached media files.
        if (root.TryGetProperty("attachments", out JsonElement attachmentsElement) &&
            attachmentsElement.ValueKind == JsonValueKind.Array)
        {
            List<string> attachmentNames = [];
            foreach (JsonElement attachment in attachmentsElement.EnumerateArray())
            {
                if (attachment.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string filePath = ReadString(attachment, "filePath").Trim();
                if (!string.IsNullOrWhiteSpace(filePath))
                {
                    attachmentNames.Add(filePath);
                }
            }

            if (attachmentNames.Count > 0)
            {
                string suffix = $"[Ekler: {string.Join(", ", attachmentNames)}]";
                content = string.IsNullOrWhiteSpace(content)
                    ? suffix
                    : $"{content.TrimEnd()}{Environment.NewLine}{Environment.NewLine}{suffix}";
            }
        }

        // Başlık boşsa ilk içerik satırından veya dosya adından anlamlı bir başlık üret.
        // Derive a meaningful title from the first line or fallback filename when untitled.
        if (string.IsNullOrWhiteSpace(title))
        {
            title = DeriveTitle(content, checklistItems, fallbackTitle);
        }

        // Etiketleri (labels) oku: ilk etiket hem klasör hem etiket olarak kullanılır.
        // Read Keep labels: first label maps to folder/tag cleanly.
        List<string> labels = [];
        if (root.TryGetProperty("labels", out JsonElement labelsElement) &&
            labelsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement labelElement in labelsElement.EnumerateArray())
            {
                if (labelElement.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string labelName = ReadString(labelElement, "name").Trim();
                if (!string.IsNullOrWhiteSpace(labelName))
                {
                    labels.Add(labelName);
                }
            }
        }

        string folderName = labels.Count > 0 ? labels[0] : DefaultFolderName;
        string tag = labels.Count > 0 ? string.Join(", ", labels) : "Keep";
        string colorHex = MapKeepColorToHex(ReadString(root, "color"));

        DateTime createdAtUtc = ReadUnixMicrosUtc(root, "createdTimestampUsec") ?? DateTime.UtcNow;
        DateTime updatedAtUtc = ReadUnixMicrosUtc(root, "userEditedTimestampUsec") ?? createdAtUtc;

        return new ParsedKeepNote(
            title,
            content,
            tag,
            folderName,
            colorHex,
            isPinned,
            isArchived,
            isTrashed,
            createdAtUtc,
            updatedAtUtc,
            checklistItems);
    }

    // Google Keep renk adlarını modern Somnia kart vurgu hex kodlarına dönüştürür.
    // Maps Google Keep color names to modern Somnia card accent hex colors.
    public static string MapKeepColorToHex(string? keepColor) =>
        (keepColor ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "RED" => "#EF4444",
            "ORANGE" => "#F97316",
            "YELLOW" => "#F59E0B",
            "GREEN" => "#10B981",
            "TEAL" => "#14B8A6",
            "BLUE" => "#38BDF8",
            "CERULEAN" => "#0EA5E9",
            "DARKBLUE" => "#3B82F6",
            "PURPLE" => "#A855F7",
            "PINK" => "#EC4899",
            "BROWN" => "#B45309",
            "GRAY" => "#64748B",
            _ => DefaultColorHex
        };

    private static string DeriveTitle(
        string content,
        IReadOnlyList<NoteChecklistItemDraft> checklistItems,
        string fallbackTitle)
    {
        if (!string.IsNullOrWhiteSpace(content))
        {
            string firstLine = content
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault()
                ?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(firstLine))
            {
                return firstLine.Length <= 60 ? firstLine : firstLine[..60].TrimEnd() + "…";
            }
        }

        if (checklistItems.Count > 0 && !string.IsNullOrWhiteSpace(checklistItems[0].Text))
        {
            string firstItem = checklistItems[0].Text;
            return firstItem.Length <= 60 ? firstItem : firstItem[..60].TrimEnd() + "…";
        }

        return string.IsNullOrWhiteSpace(fallbackTitle) ? "Başlıksız Not" : fallbackTitle.Trim();
    }

    private static bool ReadBool(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out JsonElement prop) && prop.ValueKind == JsonValueKind.True;

    private static string ReadString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out JsonElement prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString() ?? string.Empty
            : string.Empty;

    private static DateTime? ReadUnixMicrosUtc(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement prop))
        {
            return null;
        }

        long micros;
        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out long numeric))
        {
            micros = numeric;
        }
        else if (prop.ValueKind == JsonValueKind.String && long.TryParse(prop.GetString(), out long parsed))
        {
            micros = parsed;
        }
        else
        {
            return null;
        }

        if (micros <= 0)
        {
            return null;
        }

        try
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(micros / 1000L).UtcDateTime;
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }
}
