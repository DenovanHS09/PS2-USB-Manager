using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PS2UsbManager.Core
{
    public sealed class OplDiagnosticItem
    {
        public string Category { get; internal set; }
        public string Name { get; internal set; }
        public string Status { get; internal set; }
        public string Details { get; internal set; }
    }

    public sealed class OplDiagnosticReport
    {
        public string RootPath { get; internal set; }
        public IList<OplDiagnosticItem> Items { get; internal set; }
        public int IsoFilesFound { get; internal set; }
        public int ValidIsoFiles { get; internal set; }
        public int InvalidIsoFiles { get; internal set; }
        public int UsbExtremeFilesFound { get; internal set; }
        public bool HasUlConfig { get; internal set; }
        public long UlConfigLength { get; internal set; }
        public string Summary
        {
            get
            {
                return string.Format(
                    "ISO detectadas: {0} · ISO válidas: {1} · ISO con errores: {2} · archivos ul.*: {3} · ul.cfg: {4}",
                    IsoFilesFound, ValidIsoFiles, InvalidIsoFiles, UsbExtremeFilesFound,
                    HasUlConfig ? UlConfigLength.ToString("N0") + " bytes (sin interpretar)" : "no encontrado");
            }
        }
    }

    /// <summary>
    /// Read-only OPL layout inspection. It reports known folder names and checks ISO files
    /// in CD/DVD folders. It deliberately does not parse or modify ul.cfg or game parts.
    /// </summary>
    public sealed class OplUsbLayoutInspector
    {
        private static readonly string[] KnownFolders = { "CD", "DVD", "ART", "CFG", "CHT", "LNG", "THM", "VMC" };

        public OplDiagnosticReport Inspect(string rootPath)
        {
            if (String.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Selecciona la raíz de la unidad o carpeta OPL.", "rootPath");
            string root = Path.GetFullPath(rootPath);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException("No existe la carpeta seleccionada: " + root);

            var items = new List<OplDiagnosticItem>();
            var report = new OplDiagnosticReport { RootPath = root, Items = items };
            foreach (string folder in KnownFolders)
            {
                bool exists = Directory.Exists(Path.Combine(root, folder));
                items.Add(new OplDiagnosticItem
                {
                    Category = "Carpeta",
                    Name = folder,
                    Status = exists ? "Encontrada" : (folder == "CD" || folder == "DVD" ? "No encontrada" : "Opcional"),
                    Details = exists ? "Directorio presente en la raíz." :
                        (folder == "CD" || folder == "DVD" ? "No se encontró el directorio de imágenes de esta categoría." : "No es obligatoria para el diagnóstico básico.")
                });
            }

            string ulConfig = Path.Combine(root, "ul.cfg");
            report.HasUlConfig = File.Exists(ulConfig);
            if (report.HasUlConfig)
            {
                report.UlConfigLength = new FileInfo(ulConfig).Length;
                items.Add(new OplDiagnosticItem { Category = "Índice", Name = "ul.cfg", Status = "Encontrado · no interpretado",
                    Details = report.UlConfigLength.ToString("N0") + " bytes. El formato binario aún no está validado; el archivo no se ha leído ni modificado." });
            }
            else
            {
                items.Add(new OplDiagnosticItem { Category = "Índice", Name = "ul.cfg", Status = "No encontrado",
                    Details = "No se encontró el índice USBExtreme en la raíz. Esto no descarta una estructura basada en carpetas." });
            }

            foreach (string file in Directory.EnumerateFiles(root, "ul.*", SearchOption.TopDirectoryOnly))
            {
                report.UsbExtremeFilesFound++;
                var info = new FileInfo(file);
                items.Add(new OplDiagnosticItem { Category = "Archivo USBExtreme", Name = info.Name, Status = "Detectado · no interpretado",
                    Details = info.Length.ToString("N0") + " bytes. No se valida el contenido ni la secuencia de partes." });
            }

            var reader = new Iso9660Reader();
            foreach (string folder in new[] { "CD", "DVD" })
            {
                string directory = Path.Combine(root, folder);
                if (!Directory.Exists(directory)) continue;
                foreach (string file in Directory.EnumerateFiles(directory, "*.iso", SearchOption.TopDirectoryOnly))
                {
                    report.IsoFilesFound++;
                    try
                    {
                        Ps2IsoInfo iso = reader.Inspect(file);
                        report.ValidIsoFiles++;
                        items.Add(new OplDiagnosticItem { Category = "Imagen ISO", Name = folder + Path.DirectorySeparatorChar + Path.GetFileName(file),
                            Status = "ISO9660 válida", Details = "Juego: " + iso.GameId + " · " + iso.IsoLength.ToString("N0") + " bytes · " + iso.VolumeLabel });
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
                    {
                        report.InvalidIsoFiles++;
                        items.Add(new OplDiagnosticItem { Category = "Imagen ISO", Name = folder + Path.DirectorySeparatorChar + Path.GetFileName(file),
                            Status = "No validada", Details = ex.Message });
                    }
                }
            }

            if (!report.HasUlConfig && report.IsoFilesFound == 0 && report.UsbExtremeFilesFound == 0)
                items.Add(new OplDiagnosticItem { Category = "Resultado", Name = "Sin contenido OPL reconocible",
                    Status = "Revisión necesaria", Details = "No se encontraron ul.cfg, archivos ul.* ni imágenes ISO en CD/DVD. Comprueba que seleccionaste la raíz correcta." });
            else
                items.Add(new OplDiagnosticItem { Category = "Seguridad", Name = "Inspección de solo lectura",
                    Status = "Completada", Details = "No se crearon, eliminaron ni modificaron archivos. ul.cfg y las partes USBExtreme no se interpretaron." });

            return report;
        }
    }
}