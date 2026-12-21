using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Text;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class Iso9660FileSystemTests
    {
        [TestMethod]
        public void ListsRootAndExtractsFileWithoutChangingImage()
        {
            string iso = CreateImage();
            string output = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "GAME.BIN");
            try
            {
                byte[] before = File.ReadAllBytes(iso);
                var fs = new Iso9660FileSystem(iso);
                var entries = fs.ListDirectory("/");
                Assert.AreEqual(1, entries.Count);
                Assert.AreEqual("GAME.BIN", entries[0].Name);
                Assert.IsFalse(entries[0].IsDirectory);

                fs.ExtractFile(entries[0], output);
                CollectionAssert.AreEqual(Encoding.ASCII.GetBytes("PS2TEST"), File.ReadAllBytes(output));
                CollectionAssert.AreEqual(before, File.ReadAllBytes(iso));
            }
            finally
            {
                if (File.Exists(output)) File.Delete(output);
                string dir = Path.GetDirectoryName(output);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                if (File.Exists(iso)) File.Delete(iso);
            }
        }

        [TestMethod]
        public void DoesNotOverwriteExistingDestination()
        {
            string iso = CreateImage();
            string output = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
            File.WriteAllText(output, "KEEP");
            try
            {
                var fs = new Iso9660FileSystem(iso);
                var entry = fs.ListDirectory("/")[0];
                Assert.ThrowsException<IOException>(() => fs.ExtractFile(entry, output));
                Assert.AreEqual("KEEP", File.ReadAllText(output));
            }
            finally
            {
                if (File.Exists(output)) File.Delete(output);
                if (File.Exists(iso)) File.Delete(iso);
            }
        }

        [TestMethod]
        public void RejectsTraversalInDirectoryPath()
        {
            string iso = CreateImage();
            try
            {
                var fs = new Iso9660FileSystem(iso);
                Assert.ThrowsException<ArgumentException>(() => fs.ListDirectory("../outside"));
            }
            finally { if (File.Exists(iso)) File.Delete(iso); }
        }

        private static string CreateImage()
        {
            byte[] image = new byte[22 * 2048];
            int pvd = 16 * 2048;
            image[pvd] = 1;
            Encoding.ASCII.GetBytes("CD001").CopyTo(image, pvd + 1);
            image[pvd + 6] = 1;
            WriteBoth(image, pvd + 158, 20);
            WriteBoth(image, pvd + 166, 2048);
            WriteRecord(image, pvd + 156, 20, 2048, 2, new byte[] { 0 });

            int directory = 20 * 2048;
            int position = directory;
            position += WriteRecord(image, position, 20, 2048, 2, new byte[] { 0 });
            position += WriteRecord(image, position, 20, 2048, 2, new byte[] { 1 });
            WriteRecord(image, position, 21, 7, 0, Encoding.ASCII.GetBytes("GAME.BIN;1"));
            Encoding.ASCII.GetBytes("PS2TEST").CopyTo(image, 21 * 2048);
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".iso");
            File.WriteAllBytes(path, image);
            return path;
        }

        private static int WriteRecord(byte[] target, int offset, uint extent, uint length, byte flags, byte[] name)
        {
            int recordLength = 33 + name.Length + (name.Length % 2 == 0 ? 1 : 0);
            target[offset] = (byte)recordLength;
            target[offset + 1] = 0;
            WriteBoth(target, offset + 2, extent);
            WriteBoth(target, offset + 10, length);
            target[offset + 25] = flags;
            target[offset + 28] = 1;
            target[offset + 31] = 1;
            target[offset + 32] = (byte)name.Length;
            Buffer.BlockCopy(name, 0, target, offset + 33, name.Length);
            return recordLength;
        }

        private static void WriteBoth(byte[] target, int offset, uint value)
        {
            byte[] little = BitConverter.GetBytes(value);
            Buffer.BlockCopy(little, 0, target, offset, 4);
            target[offset + 4] = (byte)(value >> 24);
            target[offset + 5] = (byte)(value >> 16);
            target[offset + 6] = (byte)(value >> 8);
            target[offset + 7] = (byte)value;
        }
    }
}