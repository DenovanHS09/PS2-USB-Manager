using Microsoft.VisualStudio.TestTools.UnitTesting;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Linq;

namespace PS2UsbManager.Tests
{
    [TestClass]
    public class OplUsbLayoutInspectorTests
    {
        [TestMethod]
        public void RejectsMissingRoot()
        {
            Assert.ThrowsException<DirectoryNotFoundException>(() => new OplUsbLayoutInspector().Inspect(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
        }

        [TestMethod]
        public void ReportsKnownAndOptionalFoldersWithoutWriting()
        {
            string root = CreateTempDirectory();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "DVD"));
                Directory.CreateDirectory(Path.Combine(root, "ART"));
                var report = new OplUsbLayoutInspector().Inspect(root);
                Assert.IsTrue(report.Items.Any(x => x.Name == "DVD" && x.Status == "Encontrada"));
                Assert.IsTrue(report.Items.Any(x => x.Name == "CD" && x.Status == "No encontrada"));
                Assert.IsTrue(report.Items.Any(x => x.Name == "ART" && x.Status == "Encontrada"));
                Assert.IsFalse(File.Exists(Path.Combine(root, "ul.cfg")));
                Assert.IsTrue(Directory.Exists(Path.Combine(root, "DVD")));
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void ReportsUlConfigButDoesNotInterpretOrChangeIt()
        {
            string root = CreateTempDirectory();
            try
            {
                byte[] original = { 1, 2, 3, 4, 5 };
                string path = Path.Combine(root, "ul.cfg");
                File.WriteAllBytes(path, original);
                var report = new OplUsbLayoutInspector().Inspect(root);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
                Assert.IsTrue(report.HasUlConfig);
                Assert.AreEqual(5L, report.UlConfigLength);
                Assert.IsTrue(report.Items.Any(x => x.Name == "ul.cfg" && x.Status.Contains("no interpretado")));
            }
            finally { Directory.Delete(root, true); }
        }

        [TestMethod]
        public void DetectsUsbExtremeNamedFilesWithoutAssumingTheirFormat()
        {
            string root = CreateTempDirectory();
            try
            {
                string path = Path.Combine(root, "ul.sample.00");
                File.WriteAllBytes(path, new byte[] { 7, 8, 9 });
                var report = new OplUsbLayoutInspector().Inspect(root);
                Assert.AreEqual(1, report.UsbExtremeFilesFound);
                Assert.IsTrue(report.Items.Any(x => x.Name == "ul.sample.00" && x.Status.Contains("no interpretado")));
            }
            finally { Directory.Delete(root, true); }
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "PS2UsbManager-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}