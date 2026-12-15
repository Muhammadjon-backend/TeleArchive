using System;
using System.Collections.Generic;
using System.IO;

namespace TeleArchiveNative
{
    internal static class ArchiveGroups
    {
        internal static List<ArchiveEntry> Entries(IList<ArchiveEntry> archives, bool savedMessages)
        {
            List<ArchiveEntry> result = new List<ArchiveEntry>();
            foreach (ArchiveEntry entry in archives)
                if (entry.IsSavedMessages == savedMessages) result.Add(entry);
            return result;
        }

        internal static int PreferredIndex(AppSettings settings, bool savedMessages)
        {
            string preferredPath = savedMessages ? settings.LastSavedMessagesJsonPath : settings.LastChatJsonPath;
            for (int index = 0; index < settings.Archives.Count; index++)
            {
                ArchiveEntry entry = settings.Archives[index];
                if (entry.IsSavedMessages == savedMessages && String.Equals(entry.JsonPath, preferredPath, StringComparison.OrdinalIgnoreCase))
                    return index;
            }
            if (settings.ActiveArchive >= 0 && settings.ActiveArchive < settings.Archives.Count &&
                settings.Archives[settings.ActiveArchive].IsSavedMessages == savedMessages) return settings.ActiveArchive;
            for (int index = settings.Archives.Count - 1; index >= 0; index--)
                if (settings.Archives[index].IsSavedMessages == savedMessages) return index;
            return -1;
        }

        internal static void RestoreTypes(IList<ArchiveEntry> archives)
        {
            foreach (ArchiveEntry entry in archives)
            {
                if (!String.IsNullOrWhiteSpace(entry.ChatType) || String.IsNullOrWhiteSpace(entry.DatabasePath) || !File.Exists(entry.DatabasePath)) continue;
                try { entry.ChatType = ArchiveRepository.ReadMeta(entry.DatabasePath).Type; }
                catch { /* A broken entry remains removable from the chat list. */ }
            }
        }
    }
}
