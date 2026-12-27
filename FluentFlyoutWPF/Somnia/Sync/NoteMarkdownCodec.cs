using System.Globalization;
using System.Text;
using FluentFlyoutWPF.Somnia.Data.Entities;

namespace FluentFlyoutWPF.Somnia.Sync;

// Google Drive'da okunabilir Markdown notu için ayrıştırılmış veri kaydı.
// Parsed representation of a readable Markdown note stored in Google Drive.
public sealed record ParsedDriveNote(
    string Title,
    string Content,
    string FolderName,
    string Tag,
    string Color,
    bool IsPinned,
    bool IsArchived,
    DateTime UpdatedAtUtc,
    IReadOnlyList<(string Text, bool IsChecked, int Order)> ChecklistItems);

// Notları Google Drive 'Somnia/Notlar' klasörü için YAML frontmatter + Markdown formatına dönüştürür.
// Serializes and deserializes notes as human-readable Markdown with YAML frontmatter for Google Drive sync.
public static class NoteMarkdownCodec
{
    public static string Serialize(NoteEntity note, string folderName)
    {
        StringBuilder sb = new();
        sb.AppendLine("---");
        sb.AppendLine($"title: {EscapeSingleLine(note.Title)}");
        sb.AppendLine($"folder: {EscapeSingleLine(string.IsNullOrWhiteSpace(folderName) ? "Genel" : folderName)}");
        sb.AppendLine($"tag: {EscapeSingleLine(note.Tag)}");
        sb.AppendLine($"color: {EscapeSingleLine(note.Color)}");
        sb.AppendLine($"pinned: {(note.IsPinned ? "true" : "false")}");
        sb.AppendLine($"archived: {(note.IsArchived ? "true" : "false")}");
        sb.AppendLine($"updated_at: {DateTime.SpecifyKind(note.UpdatedAt, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture)}");
        sb.AppendLine("---");
        sb.AppendLine();

        if (!string.IsNullOrEmpty(note.Content))
        {
            sb.AppendLine(note.Content.TrimEnd());
        }

        List<NoteChecklistItemEntity> checklist = note.ChecklistItems
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.Id)
            .ToList();
        if (checklist.Count > 0)
        {
            if (!string.IsNullOrEmpty(note.Content))
            {
                sb.AppendLine();
            }

            sb.AppendLine("## Kontrol Listesi");
            foreach (NoteChecklistItemEntity item in checklist)
            {
                string mark = item.IsChecked ? "x" : " ";
                sb.AppendLine($"- [{mark}] {item.Text}");
            }
        }

        return sb.ToString();
    }

    public static ParsedDriveNote Deserialize(
        string markdown,
        string fallbackTitle,
        string fallbackFolderName,
        DateTime fallbackUpdatedAtUtc)
    {
        string normalized = (markdown ?? string.Empty).Replace("\r\n", "\n");
        Dictionary<string, string> meta = new(StringComparer.OrdinalIgnoreCase);
        string body = normalized;

        if (normalized.StartsWith("---\n", StringComparison.Ordinal))
        {
            int endIdx = normalized.IndexOf("\n---\n", 4, StringComparison.Ordinal);
            if (endIdx > 0)
            {
                string header = normalized[4..endIdx];
                foreach (string line in header.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    int colon = line.IndexOf(':');
                    if (colon > 0)
                    {
                        string key = line[..colon].Trim();
                        string value = line[(colon + 1)..].Trim();
                        meta[key] = value;
                    }
                }

                body = normalized[(endIdx + 5)..].TrimStart('\n');
            }
        }

        List<string> contentLines = [];
        List<(string Text, bool IsChecked, int Order)> checklist = [];
        int order = 0;
        bool inChecklistSection = false;

        foreach (string line in body.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.Equals("## Kontrol Listesi", StringComparison.OrdinalIgnoreCase))
            {
                inChecklistSection = true;
                continue;
            }

            if (trimmed.StartsWith("- [ ] ", StringComparison.Ordinal) ||
                trimmed.StartsWith("- [x] ", StringComparison.OrdinalIgnoreCase))
            {
                bool isChecked = trimmed.StartsWith("- [x] ", StringComparison.OrdinalIgnoreCase);
                string itemText = trimmed[6..].Trim();
                checklist.Add((itemText, isChecked, order++));
                continue;
            }

            if (!inChecklistSection || !string.IsNullOrEmpty(trimmed))
            {
                contentLines.Add(line);
            }
        }

        string title = meta.TryGetValue("title", out string? metaTitle) && !string.IsNullOrWhiteSpace(metaTitle)
            ? metaTitle
            : fallbackTitle;
        string folder = meta.TryGetValue("folder", out string? metaFolder) && !string.IsNullOrWhiteSpace(metaFolder)
            ? metaFolder
            : fallbackFolderName;
        string tag = meta.GetValueOrDefault("tag") ?? string.Empty;
        string color = meta.GetValueOrDefault("color") ?? string.Empty;
        bool isPinned = string.Equals(meta.GetValueOrDefault("pinned"), "true", StringComparison.OrdinalIgnoreCase);
        bool isArchived = string.Equals(meta.GetValueOrDefault("archived"), "true", StringComparison.OrdinalIgnoreCase);

        DateTime updatedAtUtc = meta.TryGetValue("updated_at", out string? updatedRaw) &&
                                DateTime.TryParse(
                                    updatedRaw,
                                    CultureInfo.InvariantCulture,
                                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                                    out DateTime parsedUpdated)
            ? DateTime.SpecifyKind(parsedUpdated, DateTimeKind.Utc)
            : DateTime.SpecifyKind(fallbackUpdatedAtUtc, DateTimeKind.Utc);

        string content = string.Join(Environment.NewLine, contentLines).Trim();
        return new ParsedDriveNote(title, content, folder, tag, color, isPinned, isArchived, updatedAtUtc, checklist);
    }

    public static string BuildSafeFileName(string title, int localId)
    {
        string raw = string.IsNullOrWhiteSpace(title) ? $"Not-{localId}" : title.Trim();
        char[] invalid = System.IO.Path.GetInvalidFileNameChars();
        string cleaned = new(raw.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        if (cleaned.Length > 80)
        {
            cleaned = cleaned[..80].Trim();
        }

        return $"{cleaned}.md";
    }

    private static string EscapeSingleLine(string value) =>
        (value ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
}
