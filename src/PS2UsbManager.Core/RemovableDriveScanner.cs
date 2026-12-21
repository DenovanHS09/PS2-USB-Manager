using System;
using System.Collections.Generic;
using System.IO;

namespace PS2UsbManager.Core
{
    /// <summary>
    /// Read-only inventory of logical volumes that Windows classifies as removable.
    /// This deliberately does not mount, lock, write, format, or eject any device.
    /// </summary>
    public sealed class RemovableDriveInfo
    {
        public string RootPath { get; internal set; }
        public string VolumeLabel { get; internal set; }
        public string FileSystem { get; internal set; }
        public long TotalBytes { get; internal set; }
        public long AvailableBytes { get; internal set; }
        public bool IsReady { get; internal set; }
        public string Compatibility { get; internal set; }
        public string CapacityText { get { return IsReady ? FormatBytes(AvailableBytes) + " libres / " + FormatBytes(TotalBytes) : "No disponible"; } }

        internal static string FormatBytes(long value)
        {
            string[] units = { "B", "KiB", "MiB", "GiB", "TiB" };
            double amount = Math.Max(0, value);
            int unit = 0;
            while (amount >= 1024 && unit < units.Length - 1) { amount /= 1024; unit++; }
            return amount.ToString("N1") + " " + units[unit];
        }
    }

    public sealed class RemovableDriveScanner
    {
        public IList<RemovableDriveInfo> Scan()
        {
            var result = new List<RemovableDriveInfo>();
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.DriveType != DriveType.Removable) continue;
                    bool ready = drive.IsReady;
                    string fileSystem = ready ? SafeReadFormat(drive) : String.Empty;
                    result.Add(new RemovableDriveInfo
                    {
                        RootPath = drive.Name,
                        VolumeLabel = ready ? SafeReadLabel(drive) : "(sin medio listo)",
                        FileSystem = fileSystem,
                        TotalBytes = ready ? SafeReadTotal(drive) : 0,
                        AvailableBytes = ready ? SafeReadFree(drive) : 0,
                        IsReady = ready,
                        Compatibility = RemovableDriveCompatibility.Describe(fileSystem, ready)
                    });
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (System.Security.SecurityException) { }
            }
            return result;
        }

        private static string SafeReadFormat(DriveInfo drive)
        {
            try { return drive.DriveFormat; } catch (IOException) { return String.Empty; }
        }
        private static string SafeReadLabel(DriveInfo drive)
        {
            try { return drive.VolumeLabel; } catch (IOException) { return String.Empty; }
        }
        private static long SafeReadTotal(DriveInfo drive)
        {
            try { return drive.TotalSize; } catch (IOException) { return 0; }
        }
        private static long SafeReadFree(DriveInfo drive)
        {
            try { return drive.AvailableFreeSpace; } catch (IOException) { return 0; }
        }
    }

    public static class RemovableDriveCompatibility
    {
        public static string Describe(string fileSystem, bool ready)
        {
            if (!ready) return "No disponible: inserta o prepara el medio";
            if (String.Equals(fileSystem, "FAT32", StringComparison.OrdinalIgnoreCase))
                return "FAT32 detectado · adecuado para el flujo USB estándar de OPL";
            if (String.IsNullOrWhiteSpace(fileSystem))
                return "Sistema de archivos no disponible · requiere revisión";
            return fileSystem + " detectado · no validado para el flujo USB estándar de OPL (FAT32)";
        }
    }
}
