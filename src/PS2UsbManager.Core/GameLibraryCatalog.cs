using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PS2UsbManager.Core
{
    public sealed class GameLibraryEntry
    {
        public string FileName { get; internal set; }
        public string FullPath { get; internal set; }
        public string Folder { get; internal set; }
        public string GameId { get; internal set; }
        public string VolumeLabel { get; internal set; }
        public long Length { get; internal set; }
        public string Status { get; internal set; }
        public string Details { get; internal set; }

        public GameLibraryEntry() { }

        public GameLibraryEntry(string folder, string fileName, string gameId, string volumeLabel, long length, string status, string details, string fullPath)
        {
            Folder = folder; FileName = fileName; GameId = gameId; VolumeLabel = volumeLabel; Length = length; Status = status; Details = details; FullPath = fullPath;
        }
    }

    public sealed class GameLibraryCatalog
    {
        public IList<GameLibraryEntry> Scan(string rootPath)
        {
            if (String.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Selecciona la raíz de la biblioteca OPL.", "rootPath");
            string root = Path.GetFullPath(rootPath);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException("No existe la carpeta seleccionada: " + root);
            var entries = new List<GameLibraryEntry>();
            var reader = new Iso9660Reader();
            foreach (string folder in new[] { "CD", "DVD" })
            {
                string directory = Path.Combine(root, folder);
                if (!Directory.Exists(directory)) continue;
                foreach (string path in Directory.EnumerateFiles(directory, "*.iso", SearchOption.TopDirectoryOnly).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    var item = new GameLibraryEntry { FileName = Path.GetFileName(path), FullPath = path, Folder = folder, GameId = "No identificado", VolumeLabel = String.Empty };
                    try
                    {
                        Ps2IsoInfo info = reader.Inspect(path);
                        item.GameId = info.GameId;
                        item.VolumeLabel = info.VolumeLabel ?? String.Empty;
                        item.Length = info.IsoLength;
                        item.Status = String.Equals(info.GameId, "No identificado", StringComparison.OrdinalIgnoreCase) ? "ISO válida · ID ausente" : "ISO válida";
                        item.Details = "BOOT2: " + info.BootPath;
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
                    {
                        try { item.Length = new FileInfo(path).Length; } catch { item.Length = 0; }
                        item.Status = "No validada";
                        item.Details = ex.Message;
                    }
                    entries.Add(item);
                }
            }
            var duplicateNames = new HashSet<string>(entries.GroupBy(x => x.FileName, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key), StringComparer.OrdinalIgnoreCase);
            var duplicateIds = new HashSet<string>(entries.Where(x => x.Status.StartsWith("ISO válida", StringComparison.Ordinal) && x.GameId != "No identificado").GroupBy(x => x.GameId, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key), StringComparer.OrdinalIgnoreCase);
            foreach (var item in entries)
            {
                if (duplicateNames.Contains(item.FileName)) item.Status += " · nombre repetido";
                if (duplicateIds.Contains(item.GameId)) item.Status += " · ID repetido";
            }
            return entries;
        }

        public IList<GameLibraryEntry> Filter(IEnumerable<GameLibraryEntry> entries, string search, string folder, string status)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            IEnumerable<GameLibraryEntry> result = entries;
            if (!String.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                result = result.Where(x => Contains(x.FileName, term) || Contains(x.GameId, term) || Contains(x.VolumeLabel, term) || Contains(x.FullPath, term));
            }
            if (!String.IsNullOrWhiteSpace(folder) && folder != "Todas") result = result.Where(x => String.Equals(x.Folder, folder, StringComparison.OrdinalIgnoreCase));
            if (!String.IsNullOrWhiteSpace(status) && status != "Todos")
            {
                if (status == "Con errores") result = result.Where(x => x.Status.StartsWith("No validada", StringComparison.Ordinal));
                else if (status == "Duplicados") result = result.Where(x => x.Status.IndexOf("repetido", StringComparison.OrdinalIgnoreCase) >= 0);
                else if (status == "Válidas") result = result.Where(x => x.Status.StartsWith("ISO válida", StringComparison.Ordinal));
            }
            return result.OrderBy(x => x.Folder).ThenBy(x => x.FileName, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static bool Contains(string value, string term)
        {
            return !String.IsNullOrEmpty(value) && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}