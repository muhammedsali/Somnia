// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

namespace SomniaWPF.Somnia.Data.Entities;

// Kullanıcının Outlook To Do tarzı sol menüde oluşturduğu özel görev listesi varlığı.
// SQLite entity storing user-created custom task lists displayed in the Outlook To Do sidebar.
public sealed class TaskListEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
