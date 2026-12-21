using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using PS2UsbManager.Core;
using System.IO;
using System.Text;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class UsbExtremeConfigReaderTests
    {
        [TestMethod]
        public void ReadsCanonical64ByteRecordAndItsFixedFields()
        {
            byte[] bytes = CreateRecord("Gran Turismo 4", "SLUS_209.84", 2, 0x14);
            using (var stream = new MemoryStream(bytes))
            {
                var result = new UsbExtremeConfigReader().Read(stream);
                Assert.AreEqual(1, result.Records.Count);
                Assert.IsTrue(result.IsStructurallyValid);
                Assert.AreEqual("Gran Turismo 4", result.Records[0].Name);
                Assert.AreEqual("ul.", result.Records[0].Magic);
                Assert.AreEqual("SLUS_209.84", result.Records[0].Startup);
                Assert.AreEqual((byte)2, result.Records[0].Parts);
                Assert.AreEqual("DVD", result.Records[0].MediaName);
                Assert.AreEqual(0, result.WarningCount);
            }
        }

        [TestMethod]
        public void ReadsMultipleRecordsInOrder()
        {
            byte[] first = CreateRecord("Game One", "SLUS_111.11", 1, 0x12);
            byte[] second = CreateRecord("Game Two", "SLES_222.22", 3, 0x14);
            byte[] bytes = new byte[128];
            Buffer.BlockCopy(first, 0, bytes, 0, 64);
            Buffer.BlockCopy(second, 0, bytes, 64, 64);

            var result = new UsbExtremeConfigReader().Read(new MemoryStream(bytes));

            Assert.AreEqual(2, result.Records.Count);
            Assert.AreEqual(0, result.Records[0].Index);
            Assert.AreEqual(1, result.Records[1].Index);
            Assert.AreEqual("Game Two", result.Records[1].Name);
        }

        [TestMethod]
        public void ReportsTruncatedTailWithoutTreatingItAsARecord()
        {
            byte[] bytes = new byte[67];
            Buffer.BlockCopy(CreateRecord("Game", "SLUS_123.45", 1, 0x12), 0, bytes, 0, 64);
            bytes[64] = 1; bytes[65] = 2; bytes[66] = 3;

            var result = new UsbExtremeConfigReader().Read(new MemoryStream(bytes));

            Assert.AreEqual(1, result.Records.Count);
            Assert.AreEqual(3, result.TrailingBytes);
            Assert.IsFalse(result.IsStructurallyValid);
        }

        [TestMethod]
        public void FlagsInvalidSignaturePartsAndMedia()
        {
            byte[] bytes = CreateRecord("Game", "SLUS_123.45", 1, 0x14);
            bytes[32] = (byte)'x';
            bytes[47] = 0;
            bytes[48] = 0x99;

            var result = new UsbExtremeConfigReader().Read(new MemoryStream(bytes));

            Assert.AreEqual(1, result.InvalidRecords);
            Assert.IsFalse(result.Records[0].IsValid);
            Assert.AreEqual(3, result.Records[0].Errors.Count);
        }

        [TestMethod]
        public void NonCanonicalPaddingIsWarningNotAutomaticRecordRejection()
        {
            byte[] bytes = CreateRecord("Game", "SLUS_123.45", 1, 0x12);
            bytes[49] = 0x7F;

            var record = new UsbExtremeConfigReader().Read(new MemoryStream(bytes)).Records[0];

            Assert.IsTrue(record.IsValid);
            Assert.AreEqual(1, record.Warnings.Count);
        }

        [TestMethod]
        public void FileReadDoesNotModifyUlConfig()
        {
            string path = Path.Combine(Path.GetTempPath(), "ulcfg-" + System.Guid.NewGuid().ToString("N") + ".bin");
            byte[] original = CreateRecord("Game", "SLUS_123.45", 1, 0x12);
            File.WriteAllBytes(path, original);
            try
            {
                new UsbExtremeConfigReader().Read(path);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
            }
            finally { File.Delete(path); }
        }

        private static byte[] CreateRecord(string name, string startup, byte parts, byte media)
        {
            byte[] bytes = new byte[64];
            WriteAscii(bytes, 0, 32, name);
            WriteAscii(bytes, 32, 3, "ul.");
            WriteAscii(bytes, 35, 12, startup);
            bytes[47] = parts;
            bytes[48] = media;
            bytes[53] = 0x08;
            return bytes;
        }

        private static void WriteAscii(byte[] target, int offset, int length, string value)
        {
            byte[] data = Encoding.ASCII.GetBytes(value);
            Assert.IsTrue(data.Length <= length);
            Buffer.BlockCopy(data, 0, target, offset, data.Length);
        }
    }
}