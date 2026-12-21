using System;
using System.Collections.Generic;
using System.IO;

namespace PS2UsbManager.Core
{
    public sealed class OplInstallPreflightResult
    {
        public string SourcePath { get; internal set; }
        public string TargetPath { get; internal set; }
        public Ps2IsoInfo Image { get; internal set; }
        public long RequiredBytes { get; internal set; }
        public long AvailableBytes { get; internal set; }
        public string FileSystem { get; internal set; }
        public bool SourceValid { get; internal set; }
        public bool TargetAvailable { get; internal set; }
        public bool Fat32Compatible { get; internal set; }
        public bool HasEnoughSpace { get; internal set; }
        public bool CanInstall { get { return SourceValid && TargetAvailable && Fat32Compatible && HasEnoughSpace && false; } }
        public IList<string> Checks { get; internal set; }
        public string Summary { get; internal set; }
    }

    /// <summary>
    /// Read-only checks before a future OPL installation. Never creates folders or writes to the target.
    /// </summary>
    public sealed class OplInstallPreflight
    {
        public OplInstallPreflightResult Check(string isoPath, string targetPath)
        {
            if (String.IsNullOrWhiteSpace(isoPath)) throw new ArgumentException("Selecciona una imagen ISO.", "isoPath");
            if (String.IsNullOrWhiteSpace(targetPath)) throw new ArgumentException("Selecciona la carpeta raíz de destino.", "targetPath");

            var result = new OplInstallPreflightResult
            {
                SourcePath = Path.GetFullPath(isoPath),
                TargetPath = Path.GetFullPath(targetPath),
                Checks = new List<string>()
            };

            if (!File.Exists(result.SourcePath))
            {
                result.Checks.Add("ERROR · No existe la imagen ISO de origen.");
                result.Summary = "No se puede preparar la instalación: falta la ISO.";
                return result;
            }

            try
            {
                result.Image = new Iso9660Reader().Inspect(result.SourcePath);
                result.RequiredBytes = result.Image.IsoLength;
                result.SourceValid = true;
                result.Checks.Add("Correcto · ISO9660 válida; ID: " + result.Image.GameId + ".");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                result.Checks.Add("ERROR · ISO no válida: " + ex.Message);
                result.Summary = "No se puede preparar la instalación: la ISO no superó la validación.";
                return result;
            }

            if (!Directory.Exists(result.TargetPath))
            {
                result.Checks.Add("ERROR · La carpeta de destino no existe. Esta comprobación no la creará.");
                result.Summary = "No se puede preparar la instalación: destino no disponible.";
                return result;
            }

            try
            {
                string volumeRoot = Path.GetPathRoot(result.TargetPath);
                var drive = new DriveInfo(volumeRoot);
                result.TargetAvailable = drive.IsReady;
                if (!result.TargetAvailable)
                {
                    result.Checks.Add("ERROR · La unidad de destino no está lista.");
                    result.Summary = "No se puede preparar la instalación: unidad no disponible.";
                    return result;
                }

                result.FileSystem = drive.DriveFormat;
                result.AvailableBytes = drive.AvailableFreeSpace;
                result.Fat32Compatible = String.Equals(result.FileSystem, "FAT32", StringComparison.OrdinalIgnoreCase);
                result.HasEnoughSpace = result.AvailableBytes >= result.RequiredBytes;
                result.Checks.Add((result.Fat32Compatible ? "Correcto" : "REVISAR") + " · Sistema de archivos: " + result.FileSystem + ".");
                result.Checks.Add((result.HasEnoughSpace ? "Correcto" : "ERROR") + " · Espacio libre: " + Format(result.AvailableBytes) + "; ISO: " + Format(result.RequiredBytes) + ".");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is System.Security.SecurityException)
            {
                result.Checks.Add("ERROR · No se pudo consultar la unidad: " + ex.Message);
                result.Summary = "No se pudo completar la comprobación del destino.";
                return result;
            }

            result.Checks.Add("BLOQUEADO · La escritura OPL aún no está habilitada: falta cerrar y probar la especificación binaria de ul.cfg y las convenciones de división.");
            result.Summary = result.Fat32Compatible && result.HasEnoughSpace
                ? "Requisitos básicos comprobados. La instalación real permanece deshabilitada por seguridad."
                : "Hay requisitos del destino que deben revisarse. No se ha modificado ningún archivo.";
            return result;
        }

        private static string Format(long bytes)
        {
            double value = Math.Max(0, bytes);
            string[] units = { "B", "KiB", "MiB", "GiB", "TiB" };
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
            return value.ToString("N2") + " " + units[unit];
        }
    }
}