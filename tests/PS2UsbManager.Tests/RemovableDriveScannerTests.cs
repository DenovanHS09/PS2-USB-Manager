using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class RemovableDriveScannerTests
    {
        [TestMethod]
        public void Fat32IsReportedAsStandardOplUsbFilesystem()
        {
            StringAssert.Contains(RemovableDriveCompatibility.Describe("FAT32", true), "adecuado");
        }

        [TestMethod]
        public void Fat32ComparisonIsCaseInsensitive()
        {
            StringAssert.Contains(RemovableDriveCompatibility.Describe("fat32", true), "adecuado");
        }

        [TestMethod]
        public void OtherFilesystemsAreNotMarkedAsValidated()
        {
            StringAssert.Contains(RemovableDriveCompatibility.Describe("exFAT", true), "no validado");
            StringAssert.Contains(RemovableDriveCompatibility.Describe("NTFS", true), "no validado");
        }

        [TestMethod]
        public void NotReadyVolumeDoesNotClaimCompatibility()
        {
            StringAssert.Contains(RemovableDriveCompatibility.Describe("FAT32", false), "No disponible");
        }

        [TestMethod]
        public void MissingFilesystemRequiresReview()
        {
            StringAssert.Contains(RemovableDriveCompatibility.Describe("", true), "requiere revisión");
        }
    }
}
