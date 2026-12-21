using System;
using System.Collections.Generic;
using System.IO;
using System.Management;

namespace PS2UsbManager.Core
{
    /// <summary>Physical USB disk inventory. Uses Windows WMI metadata only; never opens a device for writing.</summary>
    public sealed class PhysicalUsbDeviceInfo
    {
        public string DeviceId { get; internal set; }
        public string Model { get; internal set; }
        public string PnpDeviceId { get; internal set; }
        public string InterfaceType { get; internal set; }
        public long CapacityBytes { get; internal set; }
        public IList<string> VolumeRoots { get; internal set; }
        public string VolumeSummary
        {
            get { return VolumeRoots == null || VolumeRoots.Count == 0 ? "Sin volumen lógico asociado" : String.Join(", ", VolumeRoots); }
        }
        public string CapacityText { get { return CapacityBytes > 0 ? RemovableDriveInfo.FormatBytes(CapacityBytes) : "No disponible"; } }
    }

    public static class PhysicalUsbDeviceClassifier
    {
        public static bool IsUsb(string interfaceType, string pnpDeviceId)
        {
            return String.Equals(interfaceType, "USB", StringComparison.OrdinalIgnoreCase)
                || (!String.IsNullOrWhiteSpace(pnpDeviceId)
                    && pnpDeviceId.StartsWith("USB", StringComparison.OrdinalIgnoreCase));
        }
    }

    public sealed class PhysicalUsbDeviceScanner
    {
        public IList<PhysicalUsbDeviceInfo> Scan()
        {
            var result = new List<PhysicalUsbDeviceInfo>();
            using (var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, Model, PNPDeviceID, InterfaceType, Size FROM Win32_DiskDrive"))
            using (ManagementObjectCollection devices = searcher.Get())
            {
                foreach (ManagementObject device in devices)
                {
                    using (device)
                    {
                        string interfaceType = ReadString(device, "InterfaceType");
                        string pnpId = ReadString(device, "PNPDeviceID");
                        if (!PhysicalUsbDeviceClassifier.IsUsb(interfaceType, pnpId)) continue;

                        result.Add(new PhysicalUsbDeviceInfo
                        {
                            DeviceId = ReadString(device, "DeviceID"),
                            Model = FirstNonEmpty(ReadString(device, "Model"), "Dispositivo USB sin modelo informado"),
                            PnpDeviceId = pnpId,
                            InterfaceType = interfaceType,
                            CapacityBytes = ReadLong(device, "Size"),
                            VolumeRoots = FindVolumeRoots(device)
                        });
                    }
                }
            }
            return result;
        }

        private static IList<string> FindVolumeRoots(ManagementObject disk)
        {
            var roots = new List<string>();
            try
            {
                using (ManagementObjectCollection partitions = disk.GetRelated(
                    "Win32_DiskPartition", "Win32_DiskDriveToDiskPartition",
                    null, null, null, null, false, null))
                {
                    foreach (ManagementObject partition in partitions)
                    using (partition)
                    using (ManagementObjectCollection logicalDisks = partition.GetRelated(
                        "Win32_LogicalDisk", "Win32_LogicalDiskToPartition",
                        null, null, null, null, false, null))
                    {
                        foreach (ManagementObject logicalDisk in logicalDisks)
                        using (logicalDisk)
                        {
                            string drive = ReadString(logicalDisk, "DeviceID");
                            if (!String.IsNullOrWhiteSpace(drive))
                                roots.Add(drive.TrimEnd('\\') + "\\");
                        }
                    }
                }
            }
            catch (ManagementException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            return roots;
        }

        private static string ReadString(ManagementBaseObject item, string property)
        {
            try { return Convert.ToString(item[property]) ?? String.Empty; }
            catch (ManagementException) { return String.Empty; }
        }

        private static long ReadLong(ManagementBaseObject item, string property)
        {
            try { return Convert.ToInt64(item[property]); }
            catch (Exception ex) when (ex is ManagementException || ex is InvalidCastException || ex is FormatException || ex is OverflowException)
            { return 0; }
        }

        private static string FirstNonEmpty(string value, string fallback)
        {
            return String.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }
}
