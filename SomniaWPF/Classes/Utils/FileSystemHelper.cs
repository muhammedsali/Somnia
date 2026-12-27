// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using Windows.Storage;

namespace SomniaWPF.Classes.Utils
{
    internal class FileSystemHelper
    {
        public static string GetLogsPath()
        {
            string path;

            // the way MSIX apps choose a logs path work incredibly weirdly (i haven't figured it out), so we're searching multiple possible locations
            // first, check same path as where settings is saved
            try
            {
                path = Path.Combine(ApplicationData.Current.LocalCacheFolder.Path,
                    "Roaming",
                    "Somnia");
                if (Directory.Exists(path))
                    return path;
            }
            catch { }

            // if that doesn't work, check %appData%\Somnia
            try
            {
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Somnia");
                if (Directory.Exists(path))
                    return path;
            }
            catch { }

            // if neither of those exist, return hardcoded path
            // %localAppData%\Packages\unchihugo.Somnia_69b7b6qge1ahj\LocalCache\Roaming\Somnia
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Packages",
                "unchihugo.Somnia_69b7b6qge1ahj",
                "LocalCache",
                "Roaming",
                "Somnia"
            );
        }
    }
}