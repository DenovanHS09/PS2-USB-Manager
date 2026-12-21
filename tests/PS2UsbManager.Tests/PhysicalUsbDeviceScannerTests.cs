using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class PhysicalUsbDeviceScannerTests
    {
        [TestMethod]
        public void UsbInterfaceIsRecognized()
        {
            Assert.IsTrue(PhysicalUsbDeviceClassifier.IsUsb("USB", "SCSI\\DISK&VEN_GENERIC"));
        }

        [TestMethod]
        public void UsbPlugAndPlayIdIsRecognizedEvenWhenInterfaceIsScsi()
        {
            Assert.IsTrue(PhysicalUsbDeviceClassifier.IsUsb("SCSI", "USBSTOR\\DISK&VEN_EXTERNAL"));
        }

        [TestMethod]
        public void NonUsbDiskIsNotIncluded()
        {
            Assert.IsFalse(PhysicalUsbDeviceClassifier.IsUsb("SCSI", "SCSI\\DISK&VEN_INTERNAL"));
            Assert.IsFalse(PhysicalUsbDeviceClassifier.IsUsb("IDE", ""));
        }

        [TestMethod]
        public void UsbComparisonIsCaseInsensitive()
        {
            Assert.IsTrue(PhysicalUsbDeviceClassifier.IsUsb("usb", "usbstor\\disk"));
        }
    }
}
